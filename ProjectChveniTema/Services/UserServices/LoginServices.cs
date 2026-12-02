using System.ComponentModel.DataAnnotations;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Google.Apis.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ProjectChveniTema.Data;
using ProjectChveniTema.Dto.UserDro;
using ProjectChveniTema.Enums.UserEnums;
using ProjectChveniTema.Localization;
using ProjectChveniTema.Models;
using ProjectChveniTema.Settings;
using ProjectChveniTema.Settings.AuthSettings;

namespace ProjectChveniTema.Services.UserServices;

public record AuthResult(bool Success, string Message, int StatusCode, AuthResponse? Data = null)
{
    public static AuthResult Ok(string message, AuthResponse data) => new(true, message, 200, data);
    public static AuthResult Fail(string message, int status) => new(false, message, status);
}

public class LoginServices(
    DataBase db,
    TokenService tokens,
    IHttpClientFactory httpFactory,
    IOptions<ExternalAuthSettings> external,
    IConfiguration configuration)
{
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
    // timing-attack-ის წინააღმდეგ: მომხმარებელი რომ არ არსებობს, მაინც ვაკეთებთ BCrypt შემოწმებას
    private static readonly string DummyHash = BCrypt.Net.BCrypt.HashPassword("dummy-password", 12);

    private readonly ExternalAuthSettings _ext = external.Value;
    private readonly IConfiguration _configuration = configuration;

    // ================= IDENTIFIER =================
    private async Task<(User? User, string Type, bool Valid)> FindByIdentifierAsync(string raw)
    {
        raw = raw.Trim();

        if (raw.Contains('@'))
        {
            string email = raw.ToLowerInvariant();
            var u = await db.Users.FirstOrDefaultAsync(x => x.Email == email && !x.IsDeleted);
            return (u, "email", true);
        }

        string? phone = PhoneNormalizer.Normalize(raw);
        if (phone == null) return (null, "phone", false);

        var user = await db.Users.FirstOrDefaultAsync(x => x.Phone == phone && !x.IsDeleted);
        return (user, "phone", true);
    }

    // ექაუნთი არსებობს თუ არა (user enumeration! Controller-ზე აუცილებლად Rate Limit)
    public async Task<(bool Exists, string Type, bool Valid)> ExistsAsync(string identifier)
    {
        var (user, type, valid) = await FindByIdentifierAsync(identifier);
        return (user != null, type, valid);
    }

    // ================= LOGIN =================
    public Task<AuthResult> LoginAsync(LoginDto dto, string? ip)
        => LoginInternalAsync(dto, ip, requiredRole: null);

    public Task<AuthResult> AdminLoginAsync(LoginDto dto, string? ip)
        => LoginInternalAsync(dto, ip, requiredRole: UserEnum.Admin);

    public Task<AuthResult> StaffLoginAsync(LoginDto dto, string? ip)
        => LoginInternalAsync(dto, ip, requiredRole: UserEnum.Agent,
            alsoAllowedRole: UserEnum.Support);

    private async Task<AuthResult> LoginInternalAsync(
        LoginDto dto,
        string? ip,
        UserEnum? requiredRole,
        UserEnum? alsoAllowedRole = null)
    {
        User? user;
        if (requiredRole.HasValue)
        {
            string identifier = dto.Identifier.Trim().ToLowerInvariant();
            string? configuredAdminIdentifier = (_configuration["SeedAdmin:Email"]
                ?? _configuration["Admin:Email"])?.Trim().ToLowerInvariant();

            if (requiredRole == UserEnum.Admin)
            {
                if (!new EmailAddressAttribute().IsValid(identifier)
                    && !string.Equals(identifier, configuredAdminIdentifier, StringComparison.Ordinal))
                    return AuthResult.Fail("Enter the configured admin email or identifier.", 400);
            }
            else if (!new EmailAddressAttribute().IsValid(identifier))
            {
                return AuthResult.Fail("Enter a valid staff email address.", 400);
            }

            user = await db.Users.FirstOrDefaultAsync(x => x.Email == identifier && !x.IsDeleted);
        }
        else
        {
            var (foundUser, _, valid) = await FindByIdentifierAsync(dto.Identifier);
            if (!valid) return AuthResult.Fail(ApiTexts.Get("auth.invalidPhone"), 400);
            user = foundUser;
        }

        if (user == null)
        {
            BCrypt.Net.BCrypt.Verify(dto.Password, DummyHash);
            return AuthResult.Fail(ApiTexts.Get("auth.invalidCredentials"), 401);
        }

        if (user.LockoutEnd != null && user.LockoutEnd > DateTime.UtcNow)
            return AuthResult.Fail(ApiTexts.Get("auth.locked"), 429);

        if (!user.VerifyPassword(dto.Password))
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= MaxFailedAttempts)
            {
                user.LockoutEnd = DateTime.UtcNow.Add(LockoutDuration);
                user.FailedLoginAttempts = 0;
            }
            await db.SaveChangesAsync();
            return AuthResult.Fail(ApiTexts.Get("auth.invalidCredentials"), 401);
        }

        if (!user.IsActive)
            return AuthResult.Fail(ApiTexts.Get("auth.disabled"), 403);

        if (!user.IsVerified)
            return AuthResult.Fail(ApiTexts.Get("auth.notVerified"), 403);

        if (requiredRole.HasValue
            && user.Role != requiredRole.Value
            && user.Role != alsoAllowedRole)
            return AuthResult.Fail(ApiTexts.Get("auth.invalidCredentials"), 401);

        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;

        return AuthResult.Ok(ApiTexts.Get("auth.loginSuccess"), await IssueTokensAsync(user, ip));
    }

    // ================= GOOGLE =================
    public async Task<AuthResult> GoogleLoginAsync(GoogleLoginDto dto, string? ip)
    {
        GoogleJsonWebSignature.Payload payload;
        try
        {
            payload = await GoogleJsonWebSignature.ValidateAsync(dto.IdToken,
                new GoogleJsonWebSignature.ValidationSettings
                {
                    Audience = new[] { _ext.GoogleClientId }
                });
        }
        catch (InvalidJwtException)
        {
            return AuthResult.Fail(ApiTexts.Get("auth.googleInvalid"), 401);
        }

        if (!payload.EmailVerified)
            return AuthResult.Fail(ApiTexts.Get("auth.googleNotVerified"), 401);

        return await ExternalLoginAsync("google", payload.Subject, payload.Email,
            payload.GivenName, payload.FamilyName, payload.Picture, ip);
    }

    // ================= FACEBOOK =================
    public async Task<AuthResult> FacebookLoginAsync(FacebookLoginDto dto, string? ip)
    {
        var http = httpFactory.CreateClient();

        // 1) ტოკენი ნამდვილად ჩვენი აპისაა?
        string appToken = $"{_ext.FacebookAppId}|{_ext.FacebookAppSecret}";
        var debug = await http.GetFromJsonAsync<FbDebugResponse>(
            $"https://graph.facebook.com/debug_token?input_token={Uri.EscapeDataString(dto.AccessToken)}" +
            $"&access_token={Uri.EscapeDataString(appToken)}");

        if (debug?.Data is null || !debug.Data.IsValid || debug.Data.AppId != _ext.FacebookAppId)
            return AuthResult.Fail(ApiTexts.Get("auth.facebookInvalid"), 401);

        // 2) პროფილი
        var me = await http.GetFromJsonAsync<FbMe>(
            "https://graph.facebook.com/me?fields=id,first_name,last_name,email,picture.type(large)" +
            $"&access_token={Uri.EscapeDataString(dto.AccessToken)}");

        if (me == null || string.IsNullOrEmpty(me.Id) || me.Id != debug.Data.UserId)
            return AuthResult.Fail(ApiTexts.Get("auth.facebookProfile"), 401);

        return await ExternalLoginAsync("facebook", me.Id, me.Email,
            me.FirstName, me.LastName, me.Picture?.Data?.Url, ip);
    }

    // ================= EXTERNAL COMMON =================
    private async Task<AuthResult> ExternalLoginAsync(
        string provider, string providerId, string? email,
        string? firstName, string? lastName, string? picture, string? ip)
    {
        User? user = provider == "google"
            ? await db.Users.FirstOrDefaultAsync(u => u.GoogleId == providerId && !u.IsDeleted)
            : await db.Users.FirstOrDefaultAsync(u => u.FacebookId == providerId && !u.IsDeleted);

        if (user == null)
        {
            if (string.IsNullOrWhiteSpace(email))
                return AuthResult.Fail(ApiTexts.Get("auth.emailPermission"), 400);

            email = email.Trim().ToLowerInvariant();
            user = await db.Users.FirstOrDefaultAsync(u => u.Email == email && !u.IsDeleted);

            if (user != null)
            {
                // არსებულ ექაუნთს ვაბამთ პროვაიდერს (პროვაიდერის ემაილი ვერიფიცირებულია)
                if (!user.IsVerified)
                {
                    // არავერიფიცირებული ექაუნთი შეიძლება სხვის ემაილზე იყოს გახსნილი -> ძველ პაროლს ვხსნით
                    user.SetPasswordHash(string.Empty);
                    user.IsVerified = true;
                }
            }
            else
            {
                user = new User
                {
                    Email = email,
                    FirstName = string.IsNullOrWhiteSpace(firstName) ? "User" : firstName.Trim(),
                    LastName = lastName?.Trim() ?? string.Empty,
                    UserIMG = picture,
                    IsVerified = true,
                    Role = UserEnum.Customer
                };
                db.Users.Add(user);
            }

            if (provider == "google") user.GoogleId = providerId;
            else user.FacebookId = providerId;
        }

        if (!user.IsActive)
            return AuthResult.Fail(ApiTexts.Get("auth.disabled"), 403);

        return AuthResult.Ok(ApiTexts.Get("auth.loginSuccess"), await IssueTokensAsync(user, ip));
    }

    // ================= REFRESH (rotation + reuse detection) =================
    public async Task<AuthResult> RefreshAsync(RefreshTokenDto dto, string? ip)
    {
        string hash = TokenService.Hash(dto.RefreshToken);

        var stored = await db.Set<RefreshToken>()
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash);

        if (stored == null)
            return AuthResult.Fail(ApiTexts.Get("auth.refreshInvalid"), 401);

        // უკვე გამოყენებული ტოკენი ხელახლა მოვიდა -> ქურდობის ეჭვი, ყველა სესია იხურება
        if (stored.RevokedAt != null)
        {
            var all = await db.Set<RefreshToken>()
                .Where(t => t.UserId == stored.UserId && t.RevokedAt == null)
                .ToListAsync();
            foreach (var t in all) t.RevokedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return AuthResult.Fail(ApiTexts.Get("auth.refreshReuse"), 401);
        }

        if (stored.ExpiresAt <= DateTime.UtcNow)
            return AuthResult.Fail(ApiTexts.Get("auth.refreshExpired"), 401);

        if (!stored.User.IsActive)
            return AuthResult.Fail(ApiTexts.Get("auth.disabled"), 403);

        stored.RevokedAt = DateTime.UtcNow;

        var response = await IssueTokensAsync(stored.User, ip, stored);
        return AuthResult.Ok(ApiTexts.Get("auth.refreshed"), response);
    }

    // ================= LOGOUT =================
    public async Task<AuthResult> LogoutAsync(RefreshTokenDto dto)
    {
        string hash = TokenService.Hash(dto.RefreshToken);
        var stored = await db.Set<RefreshToken>().FirstOrDefaultAsync(t => t.TokenHash == hash);

        if (stored is { RevokedAt: null })
        {
            stored.RevokedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
        }

        return new AuthResult(true, ApiTexts.Get("auth.loggedOut"), 200);
    }

    // ================= HELPERS =================
    private async Task<AuthResponse> IssueTokensAsync(User user, string? ip, RefreshToken? replaced = null)
    {
        // ახალი User-ისთვის Id ჯერ არ არსებობს -> ჯერ ვინახავთ
        if (db.Entry(user).State == EntityState.Added)
            await db.SaveChangesAsync();

        var (access, accessExp) = tokens.CreateAccessToken(user);
        var (rawRefresh, refreshEntity) = tokens.CreateRefreshToken(user.Id, ip);

        if (replaced != null)
            replaced.ReplacedByTokenHash = refreshEntity.TokenHash;

        db.Set<RefreshToken>().Add(refreshEntity);
        await db.SaveChangesAsync();

        return new AuthResponse
        {
            AccessToken = access,
            AccessTokenExpiresAt = accessExp,
            RefreshToken = rawRefresh,
            RefreshTokenExpiresAt = refreshEntity.ExpiresAt,
            User = new AuthUserDto
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                Phone = user.Phone,
                UserIMG = user.UserIMG,
                Role = user.Role.ToString()
            }
        };
    }

    // ---- Facebook JSON models ----
    private class FbDebugResponse { [JsonPropertyName("data")] public FbDebugData? Data { get; set; } }
    private class FbDebugData
    {
        [JsonPropertyName("is_valid")] public bool IsValid { get; set; }
        [JsonPropertyName("app_id")] public string? AppId { get; set; }
        [JsonPropertyName("user_id")] public string? UserId { get; set; }
    }
    private class FbMe
    {
        [JsonPropertyName("id")] public string? Id { get; set; }
        [JsonPropertyName("first_name")] public string? FirstName { get; set; }
        [JsonPropertyName("last_name")] public string? LastName { get; set; }
        [JsonPropertyName("email")] public string? Email { get; set; }
        [JsonPropertyName("picture")] public FbPicture? Picture { get; set; }
    }
    private class FbPicture { [JsonPropertyName("data")] public FbPictureData? Data { get; set; } }
    private class FbPictureData { [JsonPropertyName("url")] public string? Url { get; set; } }
}
using System.Text.Json.Serialization;
using ProjectChveniTema.Enums.UserEnums;
using ProjectChveniTema.Services.UserServices;

namespace ProjectChveniTema.Models;

public class User : BaseEntity
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;

    // ემაილი ყოველთვის trim + lowercase, რომ "A@x.com" და "a@x.com" ორი სხვადასხვა მომხმარებელი არ გახდეს.
    // + ბაზაში UNIQUE ინდექსი (იხილე DataBase.cs)
    private string _email = string.Empty;
    public string Email
    {
        get => _email;
        set => _email = (value ?? string.Empty).Trim().ToLowerInvariant();
    }

    public string? UserIMG { get; set; }

    [JsonIgnore]
    public string PasswordHash { get; private set; } = string.Empty;

    public UserEnum Role { get; set; } = UserEnum.Customer;
    public bool IsActive { get; set; } = true;
    public bool IsVerified { get; set; } = false;

    // ===== VIP =====
    /// ბოლოს ნაყიდი VIP დონე. რეალური დონისთვის გამოიყენეთ GetEffectiveVipLevel
    public VipLevel VipLevel { get; set; } = VipLevel.Basic;

    /// VIP-ის ვადის დასასრული (Basic-ზე null)
    public DateTime? VipExpiresAt { get; set; }

    public DateTime? VipUpdatedAt { get; set; }

    /// რეალური დონე მოცემული მომენტისთვის: ვადაგასული VIP = Basic
    public VipLevel GetEffectiveVipLevel(DateTime now) =>
        VipLevel != VipLevel.Basic && VipExpiresAt is { } exp && exp > now
            ? VipLevel
            : VipLevel.Basic;

    // ===== კავშირები =====
    [JsonIgnore]
    public ICollection<Product> Products { get; set; } = new List<Product>();

    [JsonIgnore]
    public ICollection<Order> Orders { get; set; } = new List<Order>();

    [JsonIgnore]
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();

    // verification კოდი ცალკე VerificationCodes ცხრილშია
    public VerificationCode? VerificationCode { get; set; }
    public Balance? Balance { get; set; }

    // ტელეფონი ყოველთვის ნორმალიზებული (+995...) ინახება
    private string? _phone;
    public string? Phone
    {
        get => _phone;
        set => _phone = PhoneNormalizer.Normalize(value);
    }
    public bool IsPhoneVerified { get; set; } = false;

    // External login
    public string? GoogleId { get; set; }
    public string? FacebookId { get; set; }

    // Brute-force დაცვა
    public int FailedLoginAttempts { get; set; }
    public DateTime? LockoutEnd { get; set; }

    [JsonIgnore]
    public string FullName => $"{FirstName} {LastName}".Trim();   // EF-ში არ ინახება (get-only)

    public void SetPassword(string password)
        => PasswordHash = BCrypt.Net.BCrypt.HashPassword(password, workFactor: 12);

    public bool VerifyPassword(string password)
        => !string.IsNullOrEmpty(PasswordHash) && BCrypt.Net.BCrypt.Verify(password, PasswordHash);

    public void SetPasswordHash(string hash) => PasswordHash = hash;
}
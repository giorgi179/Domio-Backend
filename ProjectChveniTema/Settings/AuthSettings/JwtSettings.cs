namespace ProjectChveniTema.Settings.AuthSettings;

public class JwtSettings
{
    public string Key { get; set; } = string.Empty;        // მინ. 32 სიმბოლო
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 30;
}
namespace Products.Infrastructure.Options;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; init; } = string.Empty;

    public string Audience { get; init; } = string.Empty;

    public string Secret { get; init; } = string.Empty;

    public int ExpiryMinutes { get; init; } = 60;

    public int RefreshTokenExpiryDays { get; init; } = 7;

    public int MaxFailedLoginAttempts { get; init; } = 5;

    public int LockoutMinutes { get; init; } = 15;

    public int PasswordResetTokenExpiryMinutes { get; init; } = 15;
}

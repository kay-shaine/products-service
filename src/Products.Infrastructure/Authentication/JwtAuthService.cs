using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Products.Application.DTOs;
using Products.Application.Exceptions;
using Products.Application.Interfaces;
using Products.Domain.Entities;
using Products.Domain.Repositories;
using Products.Infrastructure.Options;

namespace Products.Infrastructure.Authentication;

public sealed class JwtAuthService : IAuthService
{
    private readonly IAuditRepository _auditRepository;
    private readonly ILogger<JwtAuthService> _logger;
    private readonly JwtOptions _options;
    private readonly IUserRepository _userRepository;

    public JwtAuthService(IUserRepository userRepository, IAuditRepository auditRepository, IOptions<JwtOptions> options, ILogger<JwtAuthService> logger)
    {
        _userRepository = userRepository;
        _auditRepository = auditRepository;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByUsernameAsync(request.Username, cancellationToken);
        if (user is null)
        {
            _logger.LogWarning("Authentication failed for unknown username {Username}", request.Username);
            await AddAuditAsync("LoginFailed", "Auth", null, request.Username, "Login failed for unknown username.", cancellationToken);
            return null;
        }

        if (user.LockoutEndAt is not null && user.LockoutEndAt > DateTime.UtcNow)
        {
            _logger.LogWarning("Locked account login attempt for username {Username}", request.Username);
            await AddAuditAsync("LoginBlocked", "User", user.Id.ToString(), user.Username, "Login blocked because the account is locked.", cancellationToken);
            return null;
        }

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= _options.MaxFailedLoginAttempts)
            {
                user.LockoutEndAt = DateTime.UtcNow.AddMinutes(_options.LockoutMinutes);
                _logger.LogWarning("User {Username} locked after repeated failed login attempts", request.Username);
            }

            await _userRepository.UpdateAsync(user, cancellationToken);
            _logger.LogWarning("Authentication failed for username {Username}", request.Username);
            await AddAuditAsync("LoginFailed", "User", user.Id.ToString(), user.Username, "Login failed because the password was incorrect.", cancellationToken);
            return null;
        }

        user.FailedLoginAttempts = 0;
        user.LockoutEndAt = null;
        user.LastLoginAt = DateTime.UtcNow;

        var response = await IssueTokensAsync(user, cancellationToken);
        await AddAuditAsync("LoginSucceeded", "User", user.Id.ToString(), user.Username, "User signed in successfully.", cancellationToken);
        return response;
    }

    public async Task<LoginResponse?> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default)
    {
        var refreshTokenHash = HashToken(request.RefreshToken);
        var user = await _userRepository.GetByRefreshTokenHashAsync(refreshTokenHash, cancellationToken);

        if (user is null
            || user.RefreshTokenRevokedAt is not null
            || user.RefreshTokenExpiresAt is null
            || user.RefreshTokenExpiresAt <= DateTime.UtcNow)
        {
            _logger.LogWarning("Invalid refresh token attempt");
            await AddAuditAsync("RefreshTokenRejected", "Auth", null, null, "Refresh token was invalid, expired, or revoked.", cancellationToken);
            return null;
        }

        var response = await IssueTokensAsync(user, cancellationToken);
        await AddAuditAsync("RefreshTokenRotated", "User", user.Id.ToString(), user.Username, "Refresh token was rotated.", cancellationToken);
        return response;
    }

    public async Task<ForgotPasswordResponse> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email, cancellationToken);
        if (user is null)
        {
            _logger.LogInformation("Password reset requested for unknown email {Email}", request.Email);
            await AddAuditAsync("PasswordResetRequested", "Auth", null, request.Email, "Password reset requested for an unknown email.", cancellationToken);
            return new ForgotPasswordResponse("If the account exists, a password reset link has been issued.", null);
        }

        var resetToken = GenerateSecureToken();
        user.PasswordResetTokenHash = HashToken(resetToken);
        user.PasswordResetTokenExpiresAt = DateTime.UtcNow.AddMinutes(_options.PasswordResetTokenExpiryMinutes);
        user.PasswordResetTokenUsedAt = null;
        await _userRepository.UpdateAsync(user, cancellationToken);

        _logger.LogInformation("Password reset token issued for user {Username}", user.Username);
        await AddAuditAsync("PasswordResetRequested", "User", user.Id.ToString(), user.Username, "Password reset token was issued.", cancellationToken);
        return new ForgotPasswordResponse("If the account exists, a password reset link has been issued.", resetToken);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email, cancellationToken)
            ?? throw new NotFoundException("The password reset request is invalid.");

        var resetTokenHash = HashToken(request.ResetToken);
        if (user.PasswordResetTokenHash != resetTokenHash
            || user.PasswordResetTokenUsedAt is not null
            || user.PasswordResetTokenExpiresAt is null
            || user.PasswordResetTokenExpiresAt <= DateTime.UtcNow)
        {
            throw new ConflictException("The password reset token is invalid or expired.");
        }

        SetPassword(user, request.NewPassword);
        user.PasswordResetTokenUsedAt = DateTime.UtcNow;
        user.PasswordResetTokenHash = null;
        user.PasswordResetTokenExpiresAt = null;
        user.RefreshTokenHash = null;
        user.RefreshTokenRevokedAt = DateTime.UtcNow;
        await _userRepository.UpdateAsync(user, cancellationToken);
        await AddAuditAsync("PasswordResetCompleted", "User", user.Id.ToString(), user.Username, "Password was reset successfully.", cancellationToken);
    }

    public async Task ChangePasswordAsync(string username, ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByUsernameAsync(username, cancellationToken)
            ?? throw new NotFoundException("The authenticated user was not found.");

        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
        {
            throw new ConflictException("The current password is incorrect.");
        }

        SetPassword(user, request.NewPassword);
        user.RefreshTokenHash = null;
        user.RefreshTokenRevokedAt = DateTime.UtcNow;
        await _userRepository.UpdateAsync(user, cancellationToken);
        await AddAuditAsync("PasswordChanged", "User", user.Id.ToString(), user.Username, "Password was changed by the authenticated user.", cancellationToken);
    }

    public async Task<AuthenticatedUserResponse> GetCurrentUserAsync(string username, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByUsernameAsync(username, cancellationToken)
            ?? throw new NotFoundException("The authenticated user was not found.");

        return new AuthenticatedUserResponse(user.Id, user.Username, user.Email, user.Role);
    }

    private async Task<LoginResponse> IssueTokensAsync(AppUser user, CancellationToken cancellationToken)
    {
        var expiresAt = DateTime.UtcNow.AddMinutes(_options.ExpiryMinutes);
        var refreshToken = GenerateSecureToken();
        var refreshTokenExpiresAt = DateTime.UtcNow.AddDays(_options.RefreshTokenExpiryDays);

        user.RefreshTokenHash = HashToken(refreshToken);
        user.RefreshTokenExpiresAt = refreshTokenExpiresAt;
        user.RefreshTokenRevokedAt = null;
        await _userRepository.UpdateAsync(user, cancellationToken);

        return new LoginResponse(CreateAccessToken(user, expiresAt), refreshToken, user.Username, user.Role, expiresAt, refreshTokenExpiresAt);
    }

    private string CreateAccessToken(AppUser user, DateTime expiresAt)
    {
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Secret));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.UniqueName, user.Username),
            new Claim("security_stamp", user.SecurityStamp),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Role, user.Role)
        };

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static void SetPassword(AppUser user, string password)
    {
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(password);
        user.PasswordChangedAt = DateTime.UtcNow;
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.FailedLoginAttempts = 0;
        user.LockoutEndAt = null;
    }

    private static string GenerateSecureToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
    }

    private static string HashToken(string token)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(hash);
    }

    private Task AddAuditAsync(
        string eventType,
        string entityName,
        string? entityId,
        string? actor,
        string summary,
        CancellationToken cancellationToken)
    {
        return _auditRepository.AddAsync(new AuditLog
        {
            Id = Guid.NewGuid(),
            EventType = eventType,
            EntityName = entityName,
            EntityId = entityId,
            Actor = string.IsNullOrWhiteSpace(actor) ? "anonymous" : actor,
            Summary = summary,
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);
    }
}

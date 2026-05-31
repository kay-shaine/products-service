namespace Products.Application.DTOs;

public sealed record LoginRequest(string Username, string Password);

public sealed record LoginResponse(
    string Token,
    string RefreshToken,
    string Username,
    string Role,
    DateTime ExpiresAt,
    DateTime RefreshTokenExpiresAt);

public sealed record RefreshTokenRequest(string RefreshToken);

public sealed record ForgotPasswordRequest(string Email);

public sealed record ForgotPasswordResponse(string Message, string? ResetToken);

public sealed record ResetPasswordRequest(string Email, string ResetToken, string NewPassword);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public sealed record AuthenticatedUserResponse(Guid Id, string Username, string Email, string Role);

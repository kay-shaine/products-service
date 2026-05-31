using Products.Application.DTOs;

namespace Products.Application.Interfaces;

public interface IAuthService
{
    Task ChangePasswordAsync(string username, ChangePasswordRequest request, CancellationToken cancellationToken = default);

    Task<ForgotPasswordResponse> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default);

    Task<AuthenticatedUserResponse> GetCurrentUserAsync(string username, CancellationToken cancellationToken = default);

    Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);

    Task<LoginResponse?> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default);

    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);
}

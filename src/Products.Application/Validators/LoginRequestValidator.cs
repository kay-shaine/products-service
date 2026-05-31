using FluentValidation;
using Products.Application.DTOs;

namespace Products.Application.Validators;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(request => request.Username).NotEmpty();
        RuleFor(request => request.Password).NotEmpty();
    }
}

public sealed class RefreshTokenRequestValidator : AbstractValidator<RefreshTokenRequest>
{
    public RefreshTokenRequestValidator()
    {
        RuleFor(request => request.RefreshToken).NotEmpty();
    }
}

public sealed class ForgotPasswordRequestValidator : AbstractValidator<ForgotPasswordRequest>
{
    public ForgotPasswordRequestValidator()
    {
        RuleFor(request => request.Email).NotEmpty().EmailAddress();
    }
}

public sealed class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(request => request.Email).NotEmpty().EmailAddress();
        RuleFor(request => request.ResetToken).NotEmpty();
        RuleFor(request => request.NewPassword)
            .NotEmpty()
            .MinimumLength(12)
            .Matches("[A-Z]").WithMessage("NewPassword must contain an uppercase letter.")
            .Matches("[a-z]").WithMessage("NewPassword must contain a lowercase letter.")
            .Matches("[0-9]").WithMessage("NewPassword must contain a number.")
            .Matches("[^a-zA-Z0-9]").WithMessage("NewPassword must contain a special character.");
    }
}

public sealed class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(request => request.CurrentPassword).NotEmpty();
        RuleFor(request => request.NewPassword)
            .NotEmpty()
            .MinimumLength(12)
            .Matches("[A-Z]").WithMessage("NewPassword must contain an uppercase letter.")
            .Matches("[a-z]").WithMessage("NewPassword must contain a lowercase letter.")
            .Matches("[0-9]").WithMessage("NewPassword must contain a number.")
            .Matches("[^a-zA-Z0-9]").WithMessage("NewPassword must contain a special character.");
    }
}

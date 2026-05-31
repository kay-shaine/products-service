using FluentValidation;
using Products.Application.DTOs;

namespace Products.Application.Validators;

public sealed class AuditLogQueryRequestValidator : AbstractValidator<AuditLogQueryRequest>
{
    private static readonly string[] EntityNames = ["Product", "User", "Auth"];

    public AuditLogQueryRequestValidator()
    {
        RuleFor(request => request.PageNumber).GreaterThan(0);
        RuleFor(request => request.PageSize).InclusiveBetween(1, 100);
        RuleFor(request => request.EntityName)
            .Must(entityName => string.IsNullOrWhiteSpace(entityName) || EntityNames.Contains(entityName, StringComparer.OrdinalIgnoreCase))
            .WithMessage("EntityName must be Product, User, or Auth.");
    }
}

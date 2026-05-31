using FluentValidation;
using Products.Application.DTOs;

namespace Products.Application.Validators;

public sealed class ProductQueryRequestValidator : AbstractValidator<ProductQueryRequest>
{
    private static readonly string[] SortColumns = ["name", "colour", "price", "quantity", "createdAt", "updatedAt"];
    private static readonly string[] SortDirections = ["asc", "desc"];

    public ProductQueryRequestValidator()
    {
        RuleFor(query => query.PageNumber).GreaterThan(0);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
        RuleFor(query => query.SortBy)
            .Must(sortBy => string.IsNullOrWhiteSpace(sortBy) || SortColumns.Contains(sortBy, StringComparer.OrdinalIgnoreCase))
            .WithMessage($"SortBy must be one of: {string.Join(", ", SortColumns)}.");
        RuleFor(query => query.SortDirection)
            .Must(direction => string.IsNullOrWhiteSpace(direction) || SortDirections.Contains(direction, StringComparer.OrdinalIgnoreCase))
            .WithMessage("SortDirection must be asc or desc.");
    }
}

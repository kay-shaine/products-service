using FluentValidation;
using Products.Application.DTOs;

namespace Products.Application.Validators;

public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator()
    {
        RuleFor(product => product.Name).NotEmpty();
        RuleFor(product => product.Colour).NotEmpty();
        RuleFor(product => product.Price).GreaterThan(0);
        RuleFor(product => product.Quantity).GreaterThanOrEqualTo(0);
    }
}

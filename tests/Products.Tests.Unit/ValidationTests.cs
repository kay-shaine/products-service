using FluentAssertions;
using Products.Application.DTOs;
using Products.Application.Validators;

namespace Products.Tests.Unit;

public sealed class ValidationTests
{
    [Fact]
    public void CreateProductRequestValidator_Should_Accept_Valid_Product()
    {
        var validator = new CreateProductRequestValidator();

        var result = validator.Validate(new CreateProductRequest("Shoes", "Running shoes", "Green", 79.99m, 9));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void CreateProductRequestValidator_Should_Reject_Invalid_Product()
    {
        var validator = new CreateProductRequestValidator();

        var result = validator.Validate(new CreateProductRequest("", "Invalid", "", 0m, -1));

        result.IsValid.Should().BeFalse();
        result.Errors.Select(error => error.PropertyName).Should().Contain(new[] { "Name", "Colour", "Price", "Quantity" });
    }

    [Fact]
    public void ResetPasswordRequestValidator_Should_Require_Strong_Password()
    {
        var validator = new ResetPasswordRequestValidator();

        var result = validator.Validate(new ResetPasswordRequest("admin@products.local", "token", "weak"));

        result.IsValid.Should().BeFalse();
        result.Errors.Select(error => error.PropertyName).Should().OnlyContain(property => property == "NewPassword");
    }

    [Fact]
    public void AuditLogQueryRequestValidator_Should_Reject_Unknown_Entity()
    {
        var validator = new AuditLogQueryRequestValidator();

        var result = validator.Validate(new AuditLogQueryRequest(null, null, "Unknown", 1, 20));

        result.IsValid.Should().BeFalse();
        result.Errors.Select(error => error.PropertyName).Should().Contain("EntityName");
    }
}

using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Products.Application.Mapping;
using Products.Application.Services;
using Products.Application.Interfaces;

namespace Products.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddAutoMapper(typeof(ProductMappingProfile));
        services.AddValidatorsFromAssemblyContaining<ProductMappingProfile>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IProductService, ProductService>();

        return services;
    }
}

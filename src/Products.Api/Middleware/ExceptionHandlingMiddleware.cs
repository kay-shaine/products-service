using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Products.Application.Exceptions;

namespace Products.Api.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly RequestDelegate _next;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception exception)
        {
            var statusCode = exception switch
            {
                NotFoundException => StatusCodes.Status404NotFound,
                ConflictException => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status500InternalServerError
            };

            if (statusCode >= StatusCodes.Status500InternalServerError)
            {
                _logger.LogError(exception, "Unhandled exception while processing {Method} {Path}", context.Request.Method, context.Request.Path);
            }
            else
            {
                _logger.LogWarning(exception, "Request failed with expected application error for {Method} {Path}", context.Request.Method, context.Request.Path);
            }

            var problem = new ProblemDetails
            {
                Title = GetTitle(statusCode),
                Detail = statusCode >= StatusCodes.Status500InternalServerError ? "The request could not be completed." : exception.Message,
                Status = statusCode,
                Instance = context.Request.Path
            };

            context.Response.ContentType = "application/problem+json";
            context.Response.StatusCode = problem.Status.Value;
            await context.Response.WriteAsync(JsonSerializer.Serialize(problem));
        }
    }

    private static string GetTitle(int statusCode)
    {
        return statusCode switch
        {
            StatusCodes.Status404NotFound => "Resource not found",
            StatusCodes.Status409Conflict => "Request conflict",
            _ => "An unexpected error occurred."
        };
    }
}

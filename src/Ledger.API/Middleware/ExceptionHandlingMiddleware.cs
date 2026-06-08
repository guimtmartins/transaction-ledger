using System.Net;
using System.Text.Json;
using Ledger.Application.Common.Exceptions;
using Ledger.Domain.Exceptions;
using ValidationException = Ledger.Application.Common.Exceptions.ValidationException;

namespace Ledger.API.Middleware;

/// <summary>
/// Global exception handler — translates domain and application exceptions into
/// consistent RFC 7807 Problem Details responses.
///
/// Exception → HTTP status mapping:
/// - NotFoundException     → 404 Not Found
/// - ValidationException   → 422 Unprocessable Entity (input shape is valid JSON, but business rules failed)
/// - DomainException       → 422 Unprocessable Entity (invariant violations, e.g. insufficient funds)
/// - Everything else       → 500 Internal Server Error (never leaks stack traces in production)
/// </summary>
public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, title, errors) = exception switch
        {
            NotFoundException notFound => (
                HttpStatusCode.NotFound,
                "Resource Not Found",
                new[] { notFound.Message }),

            ValidationException validation => (
                HttpStatusCode.UnprocessableEntity,
                "Validation Failed",
                validation.Errors.ToArray()),

            DomainException domain => (
                HttpStatusCode.UnprocessableEntity,
                "Business Rule Violation",
                new[] { domain.Message }),

            _ => (
                HttpStatusCode.InternalServerError,
                "An unexpected error occurred.",
                new[] { "Please try again or contact support." })
        };

        // Only log unexpected errors as Error; domain/validation failures are Info
        if (statusCode == HttpStatusCode.InternalServerError)
            logger.LogError(exception, "Unhandled exception for {Method} {Path}",
                context.Request.Method, context.Request.Path);
        else
            logger.LogInformation(exception, "{ExceptionType}: {Message}",
                exception.GetType().Name, exception.Message);

        var problemDetails = new
        {
            type = $"https://httpstatuses.io/{(int)statusCode}",
            title,
            status = (int)statusCode,
            errors,
            traceId = context.TraceIdentifier
        };

        context.Response.ContentType = "application/problem+json";
        context.Response.StatusCode = (int)statusCode;

        await context.Response.WriteAsync(
            JsonSerializer.Serialize(problemDetails, JsonOptions));
    }
}

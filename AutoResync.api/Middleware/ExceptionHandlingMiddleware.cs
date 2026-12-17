using System.Net;
using System.Text.Json;
using AutoResync.domain.Exceptions;

namespace AutoResync.api.Middleware;

/// <summary>
/// Global exception-handling middleware that converts domain and unexpected exceptions
/// into consistent, safe JSON error responses without leaking sensitive details.
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, title) = exception switch
        {
            NotFoundException => (HttpStatusCode.NotFound, "Resource Not Found"),
            ConflictException => (HttpStatusCode.Conflict, "Conflict"),
            ForbiddenException => (HttpStatusCode.Forbidden, "Forbidden"),
            DomainException => (HttpStatusCode.BadRequest, "Validation or Business Rule Error"),
            UnauthorizedAccessException => (HttpStatusCode.Unauthorized, "Unauthorized"),
            _ => (HttpStatusCode.InternalServerError, "An unexpected error occurred")
        };

        if (statusCode == HttpStatusCode.InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
        }
        else
        {
            _logger.LogWarning("Handled {ExceptionType} ({StatusCode}): {Message}", exception.GetType().Name, (int)statusCode, exception.Message);
        }

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var detail = statusCode == HttpStatusCode.InternalServerError && !_environment.IsDevelopment()
            ? "An internal server error occurred. Please contact support."
            : exception.Message;

        var payload = new
        {
            status = (int)statusCode,
            title,
            detail,
            traceId = context.TraceIdentifier
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
    }
}

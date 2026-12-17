using System.Net;
using AutoResync.domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace AutoResync.api.Middleware;

/// <summary>
/// Global ASP.NET Core IExceptionHandler that converts domain and unexpected exceptions
/// into RFC 9457 ProblemDetails (application/problem+json) with a stable errorCode,
/// structured field errors (when applicable), and traceId, without leaking stack traces or SQL.
/// </summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var traceId = httpContext.TraceIdentifier;

        var (statusCode, errorCode, title, detail) = exception switch
        {
            NotFoundException nf => (
                HttpStatusCode.NotFound,
                "NOT_FOUND",
                "Resource not found",
                nf.Message),
            ConflictException cf => (
                HttpStatusCode.Conflict,
                "CONFLICT",
                "Conflict detected",
                cf.Message),
            ForbiddenException fb => (
                HttpStatusCode.Forbidden,
                "FORBIDDEN",
                "Access denied",
                fb.Message),
            DomainException de => (
                HttpStatusCode.UnprocessableEntity,
                "VALIDATION_ERROR",
                "Validation or business rule error",
                de.Message),
            UnauthorizedAccessException ua => (
                HttpStatusCode.Unauthorized,
                "UNAUTHORIZED",
                "Authentication required",
                string.IsNullOrWhiteSpace(ua.Message)
                    ? "Your session is not authorized for this action. Please sign in again."
                    : ua.Message),
            _ => (
                HttpStatusCode.InternalServerError,
                "INTERNAL_ERROR",
                "Unexpected server error",
                "Something went wrong on our side while processing your request. Please try again.")
        };

        if (statusCode == HttpStatusCode.InternalServerError)
        {
            _logger.LogError(
                exception,
                "Unhandled exception [{ErrorCode}] TraceId={TraceId} on {Method} {Path}",
                errorCode,
                traceId,
                httpContext.Request.Method,
                httpContext.Request.Path);
        }
        else
        {
            _logger.LogWarning(
                "Handled {ExceptionType} [{ErrorCode}] ({StatusCode}) TraceId={TraceId}: {Message}",
                exception.GetType().Name,
                errorCode,
                (int)statusCode,
                traceId,
                exception.Message);
        }

        var problem = new ProblemDetails
        {
            Type = $"https://autoresync.local/errors/{errorCode.ToLowerInvariant().Replace('_', '-')}",
            Title = title,
            Status = (int)statusCode,
            Detail = detail,
            Instance = httpContext.Request.Path
        };
        problem.Extensions["errorCode"] = errorCode;
        problem.Extensions["traceId"] = traceId;
        problem.Extensions["errors"] = new Dictionary<string, string[]>();

        httpContext.Response.StatusCode = (int)statusCode;
        httpContext.Response.ContentType = "application/problem+json";
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }
}

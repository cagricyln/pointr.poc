using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using pointr.poc.Common.Exceptions;

namespace pointr.poc.Common.Middleware;

/// <summary>
/// Global exception handler for ASP.NET Core pipeline using .NET 8's IExceptionHandler.
/// Implements centralized error handling with proper HTTP status mapping and RFC 7807 compliance.
/// </summary>
public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, 
        Exception exception, 
        CancellationToken cancellationToken)
    {
        var problemDetails = CreateProblemDetails(httpContext, exception);
        
        // Log the exception with appropriate level based on severity
        LogException(exception, httpContext, problemDetails.Status ?? 500);

        // Set response details
        httpContext.Response.StatusCode = problemDetails.Status ?? 500;
        httpContext.Response.ContentType = "application/problem+json";

        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
        return true;
    }

    /// <summary>
    /// Creates appropriate ProblemDetails based on exception type.
    /// Maps domain exceptions to proper HTTP status codes following RFC 7807.
    /// </summary>
    private static ProblemDetails CreateProblemDetails(HttpContext context, Exception exception)
    {
        return exception switch
        {
            NotFoundException notFoundEx => new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.4",
                Title = "Resource not found",
                Status = StatusCodes.Status404NotFound,
                Detail = notFoundEx.Message,
                Instance = context.Request.Path,
                Extensions = { ["entityType"] = notFoundEx.EntityType, ["entityId"] = notFoundEx.EntityId?.ToString() }
            },
            
            ConcurrencyException concurrencyEx => new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.9",
                Title = "Concurrency conflict",
                Status = StatusCodes.Status409Conflict,
                Detail = concurrencyEx.Message,
                Instance = context.Request.Path,
                Extensions = { ["entityType"] = concurrencyEx.EntityType, ["entityId"] = concurrencyEx.EntityId?.ToString() }
            },
            
            InvalidOperationException invalidOpEx when invalidOpEx.Message.Contains("already exists") => new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.9",
                Title = "Resource conflict",
                Status = StatusCodes.Status409Conflict,
                Detail = invalidOpEx.Message,
                Instance = context.Request.Path
            },
            
            InvalidOperationException invalidOpEx when invalidOpEx.Message.Contains("does not belong to") => new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.1",
                Title = "Bad request",
                Status = StatusCodes.Status400BadRequest,
                Detail = invalidOpEx.Message,
                Instance = context.Request.Path
            },
            
            InvalidOperationException invalidOpEx => new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.1",
                Title = "Bad request",
                Status = StatusCodes.Status400BadRequest,
                Detail = invalidOpEx.Message,
                Instance = context.Request.Path
            },
            
            ArgumentException argEx => new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.1",
                Title = "Bad request",
                Status = StatusCodes.Status400BadRequest,
                Detail = argEx.Message,
                Instance = context.Request.Path,
                Extensions = { ["parameterName"] = argEx.ParamName }
            },
            
            OperationCanceledException => new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.8",
                Title = "Request timeout",
                Status = StatusCodes.Status408RequestTimeout,
                Detail = "The request was cancelled or timed out",
                Instance = context.Request.Path
            },
            
            UnauthorizedAccessException => new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.1",
                Title = "Unauthorized",
                Status = StatusCodes.Status401Unauthorized,
                Detail = "Authentication is required to access this resource",
                Instance = context.Request.Path
            },
            
            _ => new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7231#section-6.6.1",
                Title = "Internal server error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = "An unexpected error occurred while processing the request",
                Instance = context.Request.Path
            }
        };
    }

    /// <summary>
    /// Logs exceptions with appropriate log levels based on HTTP status codes.
    /// </summary>
    private void LogException(Exception exception, HttpContext context, int statusCode)
    {
        var requestPath = context.Request.Path;
        var method = context.Request.Method;
        var userAgent = context.Request.Headers.UserAgent.ToString();

        switch (statusCode)
        {
            case >= 500:
                _logger.LogError(exception, 
                    "Server error occurred for {Method} {Path}. UserAgent: {UserAgent}", 
                    method, requestPath, userAgent);
                break;
                
            case >= 400 and < 500:
                _logger.LogWarning(exception,
                    "Client error occurred for {Method} {Path}. Status: {StatusCode}. UserAgent: {UserAgent}",
                    method, requestPath, statusCode, userAgent);
                break;
                
            default:
                _logger.LogInformation(exception,
                    "Request completed for {Method} {Path}. Status: {StatusCode}",
                    method, requestPath, statusCode);
                break;
        }
    }
}
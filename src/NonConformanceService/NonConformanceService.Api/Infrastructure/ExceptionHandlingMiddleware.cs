using System.Net;
using System.Text.Json;

namespace NonConformanceService.Api.Infrastructure;

/// <summary>
/// Global exception handling middleware that converts exceptions to Problem Details responses.
/// Maps domain exceptions (KeyNotFoundException, InvalidOperationException) to appropriate HTTP status codes.
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task Invoke(HttpContext httpContext)
    {
        try
        {
            await _next(httpContext);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception");
            await HandleExceptionAsync(httpContext, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        // Default to 500 Internal Server Error
        var problem = new
        {
            type = "about:blank",
            title = "An error occurred",
            status = 500,
            detail = exception.Message
        };

        // Map domain exceptions to appropriate HTTP status codes
        if (exception is KeyNotFoundException)
        {
            problem = new { type = "about:blank", title = "Not Found", status = 404, detail = exception.Message };
            context.Response.StatusCode = (int)HttpStatusCode.NotFound;
        }
        else if (exception is InvalidOperationException)
        {
            problem = new { type = "about:blank", title = "Invalid operation", status = 400, detail = exception.Message };
            context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
        }
        else
        {
            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
        }

        // Return RFC 7807 Problem Details response
        context.Response.ContentType = "application/problem+json";
        var json = JsonSerializer.Serialize(problem);
        return context.Response.WriteAsync(json);
    }
}

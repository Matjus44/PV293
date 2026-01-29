using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace NonConformanceService.Api.Infrastructure;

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
        var problem = new
        {
            type = "about:blank",
            title = "An error occurred",
            status = 500,
            detail = exception.Message
        };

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

        context.Response.ContentType = "application/problem+json";
        var json = JsonSerializer.Serialize(problem);
        return context.Response.WriteAsync(json);
    }
}


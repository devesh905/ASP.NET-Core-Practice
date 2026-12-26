using OrderHub.Models.Exceptions;
using System.ComponentModel.DataAnnotations;

namespace OrderHub.Middleware;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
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
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception occurred while processing {Method} {Path}",
                context.Request.Method, context.Request.Path);

            if (context.Response.HasStarted)
            {
                throw;
            }

            await WriteErrorResponseAsync(context, ex);
        }
    }

    private static async Task WriteErrorResponseAsync(HttpContext context, Exception ex)
    {

        var (statusCode, errorCode, message) = ex switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "NotFound", ex.Message),
            InsufficientStockException => (StatusCodes.Status400BadRequest, "InsufficientStock", ex.Message),
            BusinessValidationException => (StatusCodes.Status400BadRequest, "ValidationError", ex.Message),
            _ => (StatusCodes.Status500InternalServerError, "ServerError", "An unexpected error occurred while processing your request.")
        };

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var payload = new
        {
            error = errorCode,
            message,
            traceId = context.TraceIdentifier
        };

        await context.Response.WriteAsJsonAsync(payload);
    }
}

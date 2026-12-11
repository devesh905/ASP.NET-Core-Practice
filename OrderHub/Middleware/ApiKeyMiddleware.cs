using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using OrderHub.Models.Configuration;

namespace OrderHub.Middleware;

public class ApiKeyMiddleware
{
    private const string ApiKeyHeaderName = "X-Api-Key";
    private readonly RequestDelegate _next;
    private readonly AuthenticationSettings _authSettings;

    public ApiKeyMiddleware(RequestDelegate next, IOptions<AuthenticationSettings> authSettings)
    {
        _next = next;
        _authSettings = authSettings.Value;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/swagger"))
        {
            await _next(context);
            return;
        }

        var endpoint = context.GetEndpoint();
        if (endpoint?.Metadata.GetMetadata<IAllowAnonymous>() is not null)
        {
            await _next(context);
            return;
        }

        if (!context.Request.Headers.TryGetValue(ApiKeyHeaderName, out var extractedKey) ||
            string.IsNullOrWhiteSpace(_authSettings.ApiKey) ||
            !string.Equals(extractedKey.ToString(), _authSettings.ApiKey, StringComparison.Ordinal))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new
            {
                error = "Unauthorized",
                message = "A valid X-Api-Key header is required."
            });
            return;
        }

        await _next(context);
    }
}

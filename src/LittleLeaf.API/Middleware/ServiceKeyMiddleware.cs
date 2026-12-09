using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace LittleLeaf.API.Middleware;

/// <summary>
/// Requires the server-only <c>X-Internal-Api-Key</c> header on every <c>/api/*</c> request.
/// Only the Next.js BFF holds this key; browsers never see it.
/// </summary>
public sealed class ServiceKeyMiddleware
{
    public const string HeaderName = "X-Internal-Api-Key";

    private readonly RequestDelegate _next;
    private readonly byte[] _expectedKey;

    public ServiceKeyMiddleware(RequestDelegate next, IConfiguration configuration)
    {
        _next = next;
        _expectedKey = Encoding.UTF8.GetBytes(configuration["Service:ApiKey"] ?? string.Empty);
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Only API routes are guarded. Health, Swagger, and /uploads are handled elsewhere.
        if (!context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
            || HttpMethods.IsOptions(context.Request.Method)
            || IsValid(context.Request.Headers[HeaderName].ToString()))
        {
            await _next(context);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        context.Response.ContentType = "application/json";

        await context.Response.WriteAsync(JsonSerializer.Serialize(new
        {
            code = "SERVICE_KEY_REQUIRED",
            message = $"A valid {HeaderName} header is required.",
            errors = (object?)null
        }));
    }

    private bool IsValid(string provided)
    {
        if (_expectedKey.Length == 0 || string.IsNullOrEmpty(provided))
            return false;

        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(provided), _expectedKey);
    }
}

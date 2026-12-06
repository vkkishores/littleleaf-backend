using System.Net;
using System.Text.Json;
using LittleLeaf.Domain.Exceptions;

namespace LittleLeaf.API.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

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
        catch (Exception ex)
        {
            await WriteErrorAsync(context, ex);
        }
    }

    private async Task WriteErrorAsync(HttpContext context, Exception exception)
    {
        var (status, code, message, errors) = exception switch
        {
            ValidationException ve => (HttpStatusCode.BadRequest, ve.Code, ve.Message, ve.Errors),
            NotFoundException nf => (HttpStatusCode.NotFound, nf.Code, nf.Message, null),
            ForbiddenException fb => (HttpStatusCode.Forbidden, fb.Code, fb.Message, null),
            UnauthorizedException ua => (HttpStatusCode.Unauthorized, ua.Code, ua.Message, null),
            ConflictException cf => (HttpStatusCode.Conflict, cf.Code, cf.Message, null),
            DomainException de => (HttpStatusCode.BadRequest, de.Code, de.Message, null),
            _ => (HttpStatusCode.InternalServerError, "SERVER_ERROR", "An unexpected error occurred.", null)
        };

        if (status == HttpStatusCode.InternalServerError)
            _logger.LogError(exception, "Unhandled exception");
        else
            _logger.LogWarning(exception, "Handled domain exception {Code}", code);

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)status;

        var payload = new
        {
            code,
            message,
            errors
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
    }
}

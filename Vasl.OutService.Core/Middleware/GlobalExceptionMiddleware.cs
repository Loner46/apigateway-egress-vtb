using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Vasl.OutService.Core.Serialization;

namespace Vasl.OutService.Core.Middleware;

/// <summary>Ловит необработанные исключения, логирует их на уровне Error и отдаёт корректный JSON-ответ.</summary>
public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task Invoke(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Необработанная ошибка: {Method} {Path}", context.Request.Method, context.Request.Path);

            if (context.Response.HasStarted)
                throw;

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json; charset=utf-8";
            try
            {
                await context.Response.WriteAsJsonAsync(
                    new { Result = -1, Comment = "Internal server error" }, VaslJson.Options);
            }
            catch (ObjectDisposedException odex)
            {
                // Response stream was already closed/disposed by other middleware; nothing we can write back.
                _logger.LogError(odex, "Failed to write error response because response stream is closed for {Method} {Path}", context.Request.Method, context.Request.Path);
            }
        }
    }
}

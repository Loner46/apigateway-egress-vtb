using System.Diagnostics;
using Microsoft.AspNetCore.Http;

namespace Vasl.OutService.Core.Middleware;

/// <summary>
/// Возвращает клиенту сквозной идентификатор запроса (X-Trace-Id), равный TraceId,
/// который автоматически проставляется во всех логах слоёв (ядро + провайдер) в рамках запроса.
/// Так ответ клиенту и записи в логах связываются одним идентификатором.
/// </summary>
public sealed class TraceIdMiddleware
{
    public const string HeaderName = "X-Trace-Id";

    private readonly RequestDelegate _next;

    public TraceIdMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public Task Invoke(HttpContext context)
    {
        var traceId = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
        context.Response.Headers[HeaderName] = traceId;
        return _next(context);
    }
}

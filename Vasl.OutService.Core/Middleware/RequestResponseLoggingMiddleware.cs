using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Text;

namespace Vasl.OutService.Core.Middleware;

/// <summary>
/// Логирует сырое тело входящего запроса и ответа.
/// </summary>
public sealed class RequestResponseLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestResponseLoggingMiddleware> _logger;

    public RequestResponseLoggingMiddleware(
        RequestDelegate next,
        ILogger<RequestResponseLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task Invoke(HttpContext context)
    {
        var request = context.Request;

        // Prometheus дергает /metrics постоянно.
        // Нет смысла читать и логировать его большой response body.
        if (request.Path.StartsWithSegments("/metrics"))
        {
            await _next(context);
            return;
        }

        // ==========================
        // REQUEST
        // ==========================

        request.EnableBuffering();

        string requestBody = string.Empty;

        if (request.Body.CanRead)
        {
            using var reader = new StreamReader(
                request.Body,
                Encoding.UTF8,
                detectEncodingFromByteOrderMarks: false,
                bufferSize: 1024,
                leaveOpen: true);

            requestBody = await reader.ReadToEndAsync();

            if (request.Body.CanSeek)
                request.Body.Position = 0;
        }

        _logger.LogDebug(
            "--> Method: {Method}, Path: {Path}, Body: {Body}",
            request.Method,
            request.Path,
            requestBody);

        // ==========================
        // RESPONSE
        // ==========================

        var originalBody = context.Response.Body;

        await using var buffer = new MemoryStream();

        context.Response.Body = buffer;

        try
        {
            // Если тут произойдет ошибка —
            // она должна уйти в GlobalExceptionMiddleware.
            await _next(context);

            // Только если _next успешно завершился,
            // читаем response.
            buffer.Position = 0;

            string responseBody;

            using (var reader = new StreamReader(
                       buffer,
                       Encoding.UTF8,
                       detectEncodingFromByteOrderMarks: false,
                       bufferSize: 1024,
                       leaveOpen: true))
            {
                responseBody = await reader.ReadToEndAsync();
            }

            _logger.LogInformation(
                "<-- {Method} {Path} HTTP {Status} {Body}",
                request.Method,
                request.Path,
                context.Response.StatusCode,
                responseBody);

            // Возвращаем позицию в начало перед копированием клиенту
            buffer.Position = 0;

            await buffer.CopyToAsync(originalBody);
        }
        catch (Exception ex)
        {
            // Здесь НЕ пишем response.
            // Только логируем и пробрасываем ошибку выше.

            _logger.LogError(
                ex,
                "Error while processing {Method} {Path}",
                request.Method,
                request.Path);

            throw;
        }
        finally
        {
            // КРИТИЧЕСКИ ВАЖНО:
            // независимо от результата всегда вернуть настоящий stream.
            context.Response.Body = originalBody;
        }
    }
}
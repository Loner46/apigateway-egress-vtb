using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Vasl.OutService.Core.Abstractions;
using Vasl.OutService.Core.Configuration;
using Vasl.OutService.Core.Middleware;
using Vasl.OutService.Core.Security;

namespace Vasl.OutService.Core.Endpoints;

/// <summary>
/// Точка подключения ядра к любому ASP.NET Core приложению:
/// <c>services.AddVaslOutService&lt;MyProvider&gt;(...)</c> и <c>app.MapVaslOutService()</c>.
/// </summary>
public static class VaslOutServiceExtensions
{
    public static IServiceCollection AddVaslOutService<TProvider>(
        this IServiceCollection services,
        Action<VaslOutServiceOptions>? configure = null)
        where TProvider : class, IPaymentProvider
    {
        services.AddOptions<VaslOutServiceOptions>();
        if (configure != null)
            services.Configure(configure);

        services.AddScoped<IPaymentProvider, TProvider>();
        services.AddSingleton<IVaslSignatureValidator, VaslSignatureValidator>();
        return services;
    }

    /// <summary>
    /// Подключает конвейер ядра: глобальная обработка ошибок (внешний слой) + сквозной TraceId +
    /// логирование сырого тела каждого запроса/ответа.
    /// Вызывать до <see cref="MapVaslOutService"/>.
    /// </summary>
    public static IApplicationBuilder UseVaslOutService(this IApplicationBuilder app)
    {
        app.UseMiddleware<GlobalExceptionMiddleware>();
        app.UseMiddleware<TraceIdMiddleware>();
        app.UseMiddleware<RequestResponseLoggingMiddleware>();
        return app;
    }

    public static IEndpointRouteBuilder MapVaslOutService(this IEndpointRouteBuilder endpoints)
    {
        var options = endpoints.ServiceProvider.GetRequiredService<IOptions<VaslOutServiceOptions>>().Value;
        var prefix = (options.RoutePrefix ?? string.Empty).TrimEnd('/');

        endpoints.MapPost($"{prefix}/checkaccount", VaslOutServiceHandlers.CheckAccount);
        endpoints.MapPost($"{prefix}/pay", VaslOutServiceHandlers.Pay);
        endpoints.MapPost($"{prefix}/checkpaymentstatus", VaslOutServiceHandlers.CheckPaymentStatus);
        endpoints.MapPost($"{prefix}/getbalance", VaslOutServiceHandlers.GetBalance);
        return endpoints;
    }
}

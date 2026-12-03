using Microsoft.Extensions.Options;
using Prometheus;
using PsVTBOutService.Configuration;
using PsVTBOutService.Configurators;
using PsVTBOutService.Services;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using Vasl.OutService.Core.Configuration;
using Vasl.OutService.Core.Endpoints;

var builder = WebApplication.CreateBuilder(args);
builder.Host.ConfigureLogger();

// Add services to the container.
builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddHealthChecks();

builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration["Redis:ConnectionString"];
    options.InstanceName = builder.Configuration["Redis:InstanceName"]; // префикс ключей
});

builder.Services.AddTransient<IRedisCacheService, RedisCacheService>();

builder.Services.AddMemoryCache();

// VTB (исходящий) настройки + HTTP-клиенты
builder.Services.Configure<VTBOptions>(builder.Configuration.GetSection("VTB"));

builder.Services.AddHttpClient<IVTBClient, VTBClient>((sp, http) =>
{
    var options = sp.GetRequiredService<IOptions<VTBOptions>>().Value;
})
.ConfigurePrimaryHttpMessageHandler(sp =>
    CreateVTBHttpHandler(sp.GetRequiredService<IOptions<VTBOptions>>().Value.ApiBaseCertificates));

builder.Services.AddHttpClient<IVTBTokenService, VTBTokenService>()
.ConfigurePrimaryHttpMessageHandler(sp =>
    CreateVTBHttpHandler(sp.GetRequiredService<IOptions<VTBOptions>>().Value.AuthCertificates));

builder.Services.AddScoped<IRedisCacheService, RedisCacheService>();
builder.Services.AddScoped<ITokenCache, TokenCache>();

// Hosted service: фоновые повторы для phone/pay при получении R300
builder.Services.AddHostedService<VtbPayRetryBackgroundService>();

// Ядро Vasl (входящий контракт) + провайдер VTB
builder.Services.Configure<VaslOutServiceOptions>(builder.Configuration.GetSection(VaslOutServiceOptions.SectionName));
builder.Services.AddVaslOutService<VTBPaymentProvider>();

var app = builder.Build();

// Конвейер ядра: глобальная обработка ошибок + сквозной TraceId (до всего остального).
app.UseVaslOutService();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

//app.UseHttpsRedirection();
app.MapGet("/api/public/ping", () => Results.Ok(new
{
    Status = "OK",
    Environment = app.Environment.EnvironmentName,
    Timestamp = DateTime.Now
}));

app.MapGet("/v1/liveness", () => Results.Ok("Service is alive"));

app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

// Эндпоинты Vasl: /checkaccount, /pay, /checkpaymentstatus, /getbalance
app.MapVaslOutService();

// Prometheus метрики endpoint
app.MapGet("/metrics", async context =>
{
    var response = context.Response;
    response.ContentType = "text/plain; version=0.0.4; charset=utf-8";

    await using var outputStream = response.Body;
    await Metrics.DefaultRegistry.CollectAndExportAsTextAsync(outputStream);
});

app.Run();

/// <summary>
/// Создает HTTP-обработчик для ВТБ API с настроенными сертификатами.
/// </summary>
/// <param name="certificates">Список сертификатов для настройки.</param>
/// <returns>Экземпляр <see cref="HttpClientHandler"/>, настроенный с указанными сертификатами.</returns>
static HttpClientHandler CreateVTBHttpHandler(List<CertificateOptions> certificates)
{
    var handler = new HttpClientHandler
    {
        AllowAutoRedirect = false
    };

    foreach (var certificate in certificates)
    {
        handler.ClientCertificates.Add(LoadCertificateFromFile(certificate.CrtPath));
        handler.ClientCertificates.Add(LoadCertificateFromFile(certificate.SubcaSSLRSA2024Path));
    }

    handler.ServerCertificateCustomValidationCallback = (_, _, _, sslPolicyErrors) =>
        (sslPolicyErrors & ~(SslPolicyErrors.RemoteCertificateChainErrors | SslPolicyErrors.RemoteCertificateNameMismatch)) == SslPolicyErrors.None;

    return handler;
}

/// <summary>
/// Загружает сертификат X.509 из файла в формате PEM на диске.
/// </summary>
/// <param name="filePath">Относительный или абсолютный путь к файлу .crt / .pem.</param>
/// <returns>Разобранный экземпляр <see cref="X509Certificate2"/>.</returns>
/// <exception cref="FileNotFoundException">Выбрасывается, если файл сертификата не существует.</exception>
/// <exception cref="InvalidOperationException">Выбрасывается, если файл не удается разобрать как сертификат.</exception>
static X509Certificate2 LoadCertificateFromFile(string filePath)
{
    if (string.IsNullOrWhiteSpace(filePath))
        throw new ArgumentException("Certificate file path is not configured.", nameof(filePath));

    // Разрешаем относительные пути относительно базовой директории приложения (bin/Debug/net8.0 или /app в Docker) ,
    // куда CopyToOutputDirectory помещает файлы сертификатов.
    var resolvedPath = Path.IsPathRooted(filePath)
        ? filePath
        : Path.Combine(AppContext.BaseDirectory, filePath);

    if (!File.Exists(resolvedPath))
        throw new FileNotFoundException(
            $"Certificate file not found: '{resolvedPath}'. " +
            $"Looked for relative path '{filePath}' under base directory '{AppContext.BaseDirectory}'.",
            resolvedPath);

    try
    {
        var pemText = File.ReadAllText(resolvedPath);
        var base64 = pemText
            .Replace("-----BEGIN CERTIFICATE-----", "")
            .Replace("-----END CERTIFICATE-----", "")
            .Replace("\n", "")
            .Replace("\r", "")
            .Trim();

        return new X509Certificate2(Convert.FromBase64String(base64));
    }
    catch (Exception ex) when (ex is not FileNotFoundException and not ArgumentException)
    {
        throw new InvalidOperationException(
            $"Failed to load certificate from '{resolvedPath}': {ex.Message}", ex);
    }
}
using Microsoft.Extensions.Options;
using PsVTBOutService.Configuration;
using PsVTBOutService.Models.Redis;
using System.Globalization;

namespace PsVTBOutService.Services;

public class VtbPayRetryBackgroundService : BackgroundService
{
    private readonly ILogger<VtbPayRetryBackgroundService> _logger;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly VTBOptions _options;

    public VtbPayRetryBackgroundService(ILogger<VtbPayRetryBackgroundService> logger, IServiceScopeFactory scopeFactory, IOptions<VTBOptions> options)
    {
        _logger = logger;
        _scopeFactory = scopeFactory;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("VTB retry background service started");

        // Определяем интервал таймера на основе конфигурации, с ограничениями от 5 до 30 секунд
        var interval = TimeSpan.FromSeconds(5);
        using var timer = new PeriodicTimer(interval);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await ProcessPendingRetries(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error while processing pending VTB pay retries");
                }
            }
        }
        finally
        {
            _logger.LogInformation("VTB retry background service stopping");
        }
    }

    private async Task ProcessPendingRetries(CancellationToken ct)
    {
        const string pendingKey = "pending_retries";

        using var scope = _scopeFactory.CreateScope();
        var cache = scope.ServiceProvider.GetRequiredService<IRedisCacheService>();
        var vtb = scope.ServiceProvider.GetRequiredService<IVTBClient>();

        var pending = await cache.GetAsync<List<string>>(pendingKey) ?? new List<string>();
        if (pending.Count == 0) return;

        var snapshot = pending.ToList(); // avoid mutation while iterating

        foreach (var redisKey in snapshot)
        {
            if (ct.IsCancellationRequested) break;

            try
            {
                var cacheObject = await cache.GetAsync<CacheObject>(redisKey);
                if (cacheObject == null)
                {
                    // Remove missing entries
                    pending.Remove(redisKey);
                    continue;
                }

                // Собираем PayRequest из сохранённого CheckResponse
                var check = cacheObject.CheckResponse;
                if (check == null)
                {
                    pending.Remove(redisKey);
                    continue;
                }

                DateTime utcTime = DateTime.UtcNow;
                TimeSpan offset = TimeSpan.FromHours(0);
                DateTimeOffset utcPlusThreeTime = new DateTimeOffset(utcTime).ToOffset(offset);
                string formattedDateTime = utcPlusThreeTime.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);

                var payRequest = new Models.Pay.PayRequest
                {
                    TransferDateTime = formattedDateTime,
                    Transfer = new Models.Pay.PayTransfer
                    {
                        MinRate = check.Transfer.MinRate,
                        Currencies = check.Transfer.Currencies,
                        Scale = check.Transfer.Scale,
                        SenderBank = new Models.Pay.SenderBank
                        {
                            OriginalAmount = check.Transfer.SenderBank.OriginalAmount,
                            CommissionAmount = check.Transfer.SenderBank.CommissionAmount,
                            FlatCommissionAmount = check.Transfer.SenderBank.FlatCommissionAmount,
                            DebitAmount = check.Transfer.SenderBank.DebitAmount,
                            Currency = check.Transfer.SenderBank.Currency
                        },
                        RecipientBank = new Models.Pay.RecipientBank
                        {
                            CreditAmount = check.Transfer.RecipientBank.CreditAmount,
                            Currency = check.Transfer.RecipientBank.Currency
                        }
                    },
                    ServiceId = cacheObject.ServiceId ?? string.Empty,
                    TransferOperationId = cacheObject.TransferOperationId,
                    VtbOperationId = cacheObject.VtbOperationId ?? string.Empty
                };

                _logger.LogInformation("Background retry phone/pay for key {RedisKey}", redisKey);

                // Используем таймаут, привязанный к опциям (меньше чем полный retry window)
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(Math.Max(10, _options.ExpireCacheTimeSeconds)));
                var resp = await vtb.PaymentAsync(payRequest, cts.Token);

                // Попытка выполнена — обновляем кэш и решаем, нужно ли удалять из очереди
                cacheObject.PayResponse = resp?.Data;

                if (resp != null && (resp.Code == "0" || resp.Code == "AR1007"))
                {
                    // Успешно принято — удаляем из очереди
                    pending.Remove(redisKey);
                    cacheObject.PayCompleted = true;
                    _logger.LogInformation("Background retry succeeded for {RedisKey}, code={Code}", redisKey, resp.Code);
                }
                else if (resp != null && resp.Code == "R300")
                {
                    // Всё ещё R300 — оставляем в очереди (следующая попытка позже)
                    _logger.LogInformation("Background retry still R300 for {RedisKey}", redisKey);
                }
                else
                {
                    // Другой окончательный ответ — удаляем и логируем
                    pending.Remove(redisKey);
                    _logger.LogWarning("Background retry finished with non-retry code for {RedisKey}: {Code}", redisKey, resp?.Code);
                }

                await cache.SetAsync(redisKey, cacheObject, TimeSpan.FromSeconds(_options.ExpireRedisCacheTimeSeconds));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Exception while processing retry for {RedisKey}", redisKey);
            }
        }

        // Сохраняем обновлённый список
        await cache.SetAsync(pendingKey, pending, TimeSpan.FromSeconds(_options.ExpireRedisCacheTimeSeconds));
    }
}

using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Vasl.OutService.Core.Abstractions;
using Vasl.OutService.Core.Models;
using Vasl.OutService.Core.Security;
using Vasl.OutService.Core.Serialization;

namespace Vasl.OutService.Core.Endpoints;

/// <summary>Обработчики HTTP-эндпоинтов Vasl: проверка подписи → вызов провайдера → ответ.</summary>
internal static class VaslOutServiceHandlers
{
    // Единая категория логов ядра — попадает в те же приёмники, что и логи приложения.
    private const string Category = "Vasl.OutService.Core";

    public static async Task<IResult> CheckAccount(HttpContext ctx, IPaymentProvider provider, IVaslSignatureValidator validator, ILoggerFactory loggerFactory)
    {
        var log = loggerFactory.CreateLogger(Category);
        var request = await ReadReqAsync(ctx, log);
        if (request is null)
        {
            log.LogWarning("checkaccount: некорректный JSON запроса");
            return Json(new CheckAccountResponse { Result = -1, Comment = "Invalid JSON" });
        }

        log.LogDebug("checkaccount: partnerTransactionId={PartnerTransactionId} serviceId={ServiceId} receiver={Receiver}",
            request.PartnerTransactionId, request.ServiceId, request.CallsigNumber);

        if (!validator.Validate(request, includeId: false))
        {
            log.LogWarning("checkaccount: неверная подпись, partnerTransactionId={PartnerTransactionId}", request.PartnerTransactionId);
            return Json(new CheckAccountResponse { Result = -1, Comment = "Invalid signature" });
        }

        var result = await provider.CheckAccountAsync(request, ctx.RequestAborted);
        log.LogInformation("checkaccount -> Result={Result} receiver={Receiver} info=[{Info}] comment={Comment}, partnerTransactionId={PartnerTransactionId}",
            result.Result, request.CallsigNumber, Describe(result.Params), result.Comment, request.PartnerTransactionId);
        return Json(result);
    }

    public static async Task<IResult> Pay(HttpContext ctx, IPaymentProvider provider, IVaslSignatureValidator validator, ILoggerFactory loggerFactory)
    {
        var log = loggerFactory.CreateLogger(Category);
        var request = await ReadAsync(ctx, log);
        if (request is null)
        {
            log.LogWarning("pay: некорректный JSON запроса");
            return Json(new PSAnswer { Result = -1, Comment = "Invalid JSON" });
        }

        log.LogDebug("pay: id={Id} partnerId={PartnerId} serviceId={ServiceId} amount={Amount} receiver={Receiver}",
            request.Id, request.PartnerId, request.ServiceId, request.Amount, request.CallsigNumber);

        if (!validator.Validate(request, includeId: true))
        {
            log.LogWarning("pay: неверная подпись, id={Id} partnerId={PartnerId}", request.Id, request.PartnerId);
            return Json(new PSAnswer { Result = -1, Comment = "Invalid signature" });
        }

        var result = await provider.PayAsync(request, ctx.RequestAborted);
        log.LogInformation("pay -> Result={Result} Status={Status} tx={Tx} comment={Comment}, id={Id}",
            result.Result, result.Status, result.TransactionId, result.Comment, request.Id);
        return Json(result);
    }

    public static async Task<IResult> CheckPaymentStatus(HttpContext ctx, IPaymentProvider provider, IVaslSignatureValidator validator, ILoggerFactory loggerFactory)
    {
        var log = loggerFactory.CreateLogger(Category);
        var request = await ReadAsync(ctx, log);
        if (request is null)
        {
            log.LogWarning("checkpaymentstatus: некорректный JSON запроса");
            return Json(new PSAnswer { Result = -1, Comment = "Invalid JSON" });
        }

        log.LogDebug("checkpaymentstatus: id={Id} partnerId={PartnerId}", request.Id, request.PartnerId);

        if (!validator.Validate(request, includeId: false))
        {
            log.LogWarning("checkpaymentstatus: неверная подпись, id={Id} partnerId={PartnerId}", request.Id, request.PartnerId);
            return Json(new PSAnswer { Result = -1, Comment = "Invalid signature" });
        }

        var result = await provider.CheckPaymentStatusAsync(request, ctx.RequestAborted);
        log.LogInformation("checkpaymentstatus -> Result={Result} Status={Status}, id={Id}",
            result.Result, result.Status, request.Id);
        return Json(result);
    }

    public static async Task<IResult> GetBalance(HttpContext ctx, IPaymentProvider provider, IVaslSignatureValidator validator, ILoggerFactory loggerFactory)
    {
        var log = loggerFactory.CreateLogger(Category);
        var request = await ReadAsync(ctx, log);
        if (request is null)
        {
            log.LogWarning("getbalance: некорректный JSON запроса");
            return Results.Json(new { Result = -1, Comment = "Invalid JSON" }, VaslJson.Options);
        }

        log.LogDebug("getbalance: partnerId={PartnerId}", request.PartnerId);

        if (!validator.Validate(request, includeId: false))
        {
            log.LogWarning("getbalance: неверная подпись, partnerId={PartnerId}", request.PartnerId);
            return Results.Json(new { Result = -1, Comment = "Invalid signature" }, VaslJson.Options);
        }

        var result = await provider.GetBalanceAsync(request, ctx.RequestAborted);
        log.LogInformation("getbalance -> Balance={Balance} Overdraft={Overdraft}, partnerId={PartnerId}",
            result.Balance, result.Overdraft, request.PartnerId);
        return Json(result);
    }

    /// <summary>Params ответа checkaccount в компактном виде для лога: "Fio=Иванов И.И.; IsIdentified=1".</summary>
    private static string Describe(List<CheckAccountParams> pars)
        => pars.Count == 0 ? "-" : string.Join("; ", pars.Select(p => $"{p.Comment}={p.ContractNumber}"));

    private static async Task<RecivePayModel?> ReadAsync(HttpContext ctx, ILogger log)
    {
        try
        {
            return await JsonSerializer.DeserializeAsync<RecivePayModel>(ctx.Request.Body, VaslJson.Options, ctx.RequestAborted);
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "Не удалось разобрать тело запроса");
            return null;
        }
    }

    private static async Task<PSRequest?> ReadReqAsync(HttpContext ctx, ILogger log)
    {
        try
        {
            return await JsonSerializer.DeserializeAsync<PSRequest>(ctx.Request.Body, VaslJson.Options, ctx.RequestAborted);
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "Не удалось разобрать тело запроса");
            return null;
        }
    }

    private static IResult Json(object value) => Results.Json(value, VaslJson.Options);
}

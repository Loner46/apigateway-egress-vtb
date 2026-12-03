using Microsoft.Extensions.Options;
using PsVTBOutService.Configuration;
using PsVTBOutService.Models.Check;
using PsVTBOutService.Models.Common;
using PsVTBOutService.Models.Pay;
using PsVTBOutService.Models.Redis;
using PsVTBOutService.Models.Search;
using PsVTBOutService.Models.Status;
using System.Globalization;
using System.Text.Json;
using Vasl.OutService.Core.Abstractions;
using Vasl.OutService.Core.Enums;
using Vasl.OutService.Core.Models;

namespace PsVTBOutService.Services;

/// <summary>Реализация контракта Vasl через VTB API (search / check / pay / status).</summary>
public sealed class VTBPaymentProvider : IPaymentProvider
{
    private readonly IVTBClient _VTB;
    private readonly ILogger<VTBPaymentProvider> _logger;
    private readonly IRedisCacheService _cache;
    private readonly VTBOptions _options;
    const string pendingKey = "pending_retries";

    public VTBPaymentProvider(IVTBClient VTB, ILogger<VTBPaymentProvider> logger, IRedisCacheService cache, IOptions<VTBOptions> options)
    {
        _VTB = VTB;
        _logger = logger;
        _cache = cache;
        _options = options.Value;
    }

    public async Task<CheckAccountResponse> CheckAccountAsync(PSRequest psRequest, CancellationToken ct = default)
    {
        _logger.LogInformation("Check Method: Number={CallsigNumber}, ServiceId={ServiceId}", psRequest.CallsigNumber, psRequest.ServiceId);
        // Получение transferOperationId и vtbOperationId из редиса, используя ключ, сформированный из CallsigNumber и PhoneNumber
        var senderNumber = psRequest.Params?.FirstOrDefault(p => p.Comment == "PhoneNumber")?.Values ?? string.Empty;
        var redisKey = $"{psRequest.CallsigNumber}_{senderNumber}";
        var cache = await _cache.GetAsync<CacheObject>(redisKey);
        var transferOperationId = string.Empty;

        if (cache is null || cache.TransferOperationId == Guid.Empty)
        {
            transferOperationId = Guid.NewGuid().ToString();
        }
        else
        {
            transferOperationId = cache.TransferOperationId.ToString();
        }

        var response = new CheckAccountResponse();
        if (!Guid.TryParse(transferOperationId, out Guid transferOperationIdGuid))
        {
            _logger.LogWarning("Checkaccount process failed before phone/search operation. Invalid transferOperationId");
            return new CheckAccountResponse { Result = (int)VaslResult.Fail, Comment = "Invalid transferOperationId" };
        }

        try
        {
            if (psRequest.Params?.FirstOrDefault(p => p.Comment == "Birthday") == null)
            {
                _logger.LogWarning("Checkaccount process failed before phone/search operation. Birthday data is required!");
                return new CheckAccountResponse { Result = (int)VaslResult.Fail, Comment = "Birthday is missing!" };
            }
            string birthday = psRequest.Params?.FirstOrDefault(p => p.Comment == "Birthday")?.Values ?? string.Empty;
            if (!(DateOnly.TryParseExact(birthday, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly result)))
            {
                _logger.LogWarning("Checkaccount process failed before phone/search operation. Invalid birthday format");
                return new CheckAccountResponse { Result = (int)VaslResult.Fail, Comment = "Invalid birthday format" };
            }
            if (psRequest.CallsigNumber == null)
            {
                _logger.LogWarning("Checkaccount process failed before phone/search operation. Reciever's phone number is required!");
                return new CheckAccountResponse { Result = (int)VaslResult.Fail, Comment = "Reciever's phone number is missing" };
            }
            psRequest.CallsigNumber = psRequest.CallsigNumber.Trim().Replace("+", "");

            if ((psRequest.CallsigNumber.StartsWith("7") && psRequest.CallsigNumber.Length == 11) || (psRequest.CallsigNumber.StartsWith("77") && psRequest.CallsigNumber.Length == 12) || psRequest.CallsigNumber.Length == 10)
            {
                psRequest.CallsigNumber = "7" + psRequest.CallsigNumber.Substring(psRequest.CallsigNumber.Length - 10);
            }

            if (psRequest.Params?.FirstOrDefault(p => p.Comment == "CountryCode") == null || string.IsNullOrEmpty(psRequest.Params?.FirstOrDefault(p => p.Comment == "CountryCode")?.Values))
            {
                _logger.LogWarning("Checkaccount process failed before phone/search operation. Sender's documents country code is required!");
                return new CheckAccountResponse { Result = (int)VaslResult.Fail, Comment = "Sender's documents country code is required" };
            }

            var countryCode = psRequest.Params?.FirstOrDefault(p => p.Comment == "CountryCode")?.Values ?? "";

            if (string.IsNullOrWhiteSpace(countryCode) || countryCode.Length != 3)
            {
                _logger.LogWarning("Checkaccount process failed before phone/search operation. Sender's documents country code is invalid!");
                return new CheckAccountResponse { Result = (int)VaslResult.Fail, Comment = "Sender's documents country code is invalid" };
            }
            var fio = string.Empty;
            var firstName = psRequest.Params?.FirstOrDefault(p => p.Comment == "Name")?.Values ?? string.Empty;
            var lastName = psRequest.Params?.FirstOrDefault(p => p.Comment == "LastName")?.Values ?? string.Empty;
            var middleName = psRequest.Params?.FirstOrDefault(p => p.Comment == "MiddleName")?.Values ?? string.Empty;


            DocumentData documentData = countryCode switch
            {
                "RUS" => new DocumentData
                {
                    Type = "PASSPORT_RU",
                    PassportRu = new PassportRu
                    {
                        CountryCode = psRequest.Params?.FirstOrDefault(p => p.Comment == "CountryCode")?.Values ?? string.Empty,
                        Series = psRequest.Params?.FirstOrDefault(p => p.Comment == "PassportSeries")?.Values ?? string.Empty,
                        Number = psRequest.Params?.FirstOrDefault(p => p.Comment == "PassportNumber")?.Values ?? string.Empty,
                        IssueDate = DateOnly.TryParseExact(psRequest.Params?.FirstOrDefault(p => p.Comment == "PassportIssueDate")?.Values, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly issueDate) ? issueDate : default,
                        IssuerCode = "0",
                        Issuer = psRequest.Params?.FirstOrDefault(p => p.Comment == "PassportIssuedBy")?.Values ?? string.Empty
                    }
                },
                _ => new DocumentData
                {
                    Type = "PASSPORT_FOREIGN",
                    PassportForeign = new PassportForeign
                    {
                        CountryCode = psRequest.Params?.FirstOrDefault(p => p.Comment == "CountryCode")?.Values ?? string.Empty,
                        Series = psRequest.Params?.FirstOrDefault(p => p.Comment == "PassportSeries")?.Values ?? string.Empty,
                        Number = psRequest.Params?.FirstOrDefault(p => p.Comment == "PassportNumber")?.Values ?? string.Empty,
                        IssueDate = DateOnly.TryParseExact(psRequest.Params?.FirstOrDefault(p => p.Comment == "PassportIssueDate")?.Values, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly foreignIssueDate) ? foreignIssueDate : default,
                        Issuer = psRequest.Params?.FirstOrDefault(p => p.Comment == "PassportIssuedBy")?.Values ?? string.Empty,
                        ExpiryDate = DateOnly.TryParseExact(psRequest.Params?.FirstOrDefault(p => p.Comment == "PassportIssueDate")?.Values, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly expiryDate) ? expiryDate.AddYears(10).AddDays(-1) : default
                    }
                }
            };

            var request = new SearchRequest
            {
                Recipient = new Recipient { Number = $"00{psRequest.CallsigNumber}" },
                Sender = new Sender
                {
                    FirstName = psRequest.Params?.FirstOrDefault(p => p.Comment == "Name")?.Values ?? string.Empty,
                    LastName = psRequest.Params?.FirstOrDefault(p => p.Comment == "LastName")?.Values ?? string.Empty,
                    FullName = $"{lastName} {firstName} {middleName}".Trim(),
                    Gender = psRequest.Params?.FirstOrDefault(p => p.Comment == "Gender")?.Values?.ToUpper() ?? string.Empty,
                    CountryOfCitizenship = psRequest.Params?.FirstOrDefault(p => p.Comment == "CountryOfCitizenship")?.Values ?? string.Empty,
                    CountryOfResidence = psRequest.Params?.FirstOrDefault(p => p.Comment == "CountryOfResidence")?.Values ?? string.Empty,
                    Birthday = result,
                    TaxNumber = psRequest.Params?.FirstOrDefault(p => p.Comment == "TaxNumber")?.Values ?? string.Empty,
                    Documents = documentData,
                    Address = new Address
                    {
                        CountryCode = psRequest.Params?.FirstOrDefault(p => p.Comment == "CountryCode")?.Values ?? string.Empty,
                        FullAddressFreeFormat = psRequest.Params?.FirstOrDefault(p => p.Comment == "FullAddress")?.Values ?? string.Empty
                    },
                    Identifier = new Identifier
                    {
                        Account = psRequest.Params?.FirstOrDefault(p => p.Comment == "Account")?.Values ?? string.Empty,
                        Phone = psRequest.Params?.FirstOrDefault(p => p.Comment == "PhoneNumber")?.Values ?? string.Empty
                    },
                },
                ServiceId = psRequest.ServiceId,
                TransferOperationId = transferOperationIdGuid
            };

            var resp = await _VTB.SearchAsync(request, ct);

            if(resp.Code == "AR1024")
            {
                await _cache.RemoveAsync(redisKey);
            }

            if (resp.Code == "0")
            {
                // Проверка ответа
                if (string.IsNullOrEmpty(resp.Data?.VtbOperationId.ToString()))
                {
                    _logger.LogWarning("Missing VtbOperationId");
                    response.Result = (int)ResultType.Failed;
                    response.Comment = resp.Message;
                    _logger.LogError("CheckAccount | Return Response : {Response}", JsonSerializer.Serialize(response));
                    return response;
                }

                // Создания параметров ответа
                var pars = new List<CheckAccountParams>();
                if (resp.Data is not null)
                {
                    fio = resp.Data.Recipient?.FullName;
                    pars.Add(new CheckAccountParams { Comment = resp.Data.Recipient?.FullName ?? string.Empty, FixAmount = 0, ContractNumber = null });
                }

                // Кэширование
                if (cache == null)
                {
                    var cacheObject = new CacheObject
                    {
                        PhoneNumber = senderNumber,
                        FIO = fio,
                        TransferOperationId = transferOperationIdGuid,
                        VtbOperationId = resp.Data?.VtbOperationId.ToString() ?? string.Empty,
                        SearchResponse = resp.Data
                    };
                    await _cache.SetAsync(redisKey, cacheObject);
                }

                return new CheckAccountResponse { Result = (int)VaslResult.Success, Comment = resp.Message, Params = pars };
            }

            response.Result = (int)ResultType.Failed;
            response.Comment = resp.Message;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error in check transfer");
            response.Result = (int)ResultType.Failed;
            response.Comment = $"Internal error.{ex.Message}";
            return response;
        }

        _logger.LogInformation($"CheckAccount | Return Response : {JsonSerializer.Serialize(response)}");
        return response;
    }

    public async Task<PSAnswer> PayAsync(RecivePayModel psRequest, CancellationToken ct = default)
    {
        // Получение transferOperationId и vtbOperationId из редиса, используя ключ, сформированный из CallsigNumber и PhoneNumber
        var senderNumber = psRequest.Params?.FirstOrDefault(p => p.Comment == "PhoneNumber")?.Values ?? string.Empty;
        var redisKey = $"{psRequest.CallsigNumber}_{senderNumber}";
        var redisKeyForPhone = psRequest.Id.ToString();

        var response = new PSAnswer();

        // Проверка наличия кэша с transferOperationId и vtbOperationId
        var cache = await _cache.GetAsync<CacheObject>(redisKey);
        var cacheForPhone = await _cache.GetAsync<string>(redisKeyForPhone);
        if (cache == null || cache.TransferOperationId == Guid.Empty || cache.VtbOperationId == null)
        {
            _logger.LogWarning("Payment process failed. Missing transferOperationId or VtbOperationId");
            await _cache.RemoveAsync(redisKey);
            return new PSAnswer { Result = (int)VaslResult.Success, Status = (int)VaslTransactionStatus.Canceled, Comment = "Payment process failed. Missing transferOperationId or VtbOperationId." };
        }

        var transferOperationId = cache.TransferOperationId.ToString();
        var vtbOperationId = cache.VtbOperationId;

        if (!Guid.TryParse(transferOperationId, out Guid transferOperationIdGuid))
        {
            _logger.LogWarning("Payment process failed before phone/check operation. Invalid transferOperationId");
            await _cache.RemoveAsync(redisKey);
            return new PSAnswer { Result = (int)VaslResult.Success, Status = (int)VaslTransactionStatus.Canceled, Comment = "Invalid transferOperationId" };
        }

        DateTime utcTime = DateTime.UtcNow;
        TimeSpan offset = TimeSpan.FromHours(0);
        DateTimeOffset utcPlusThreeTime = new DateTimeOffset(utcTime).ToOffset(offset);
        string formattedDateTime = utcPlusThreeTime.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);

        try
        {
            // Запрос на phone/check
            var request = new CheckRequest
            {
                Transfer = new CheckTransfer
                {
                    Amount = Math.Round(psRequest.Amount, 2),
                    Currency = "RUB",
                },
                ServiceId = psRequest.ServiceId,
                TransferOperationId = transferOperationIdGuid,
                VtbOperationId = vtbOperationId
            };
            var checkResp = await _VTB.CheckAsync(request, ct);
            if (checkResp is null)
            {
                _logger.LogWarning("Check failed for transferOperationId: {TransferOperationId}, Check response is null", transferOperationId);
                await _cache.RemoveAsync(redisKey);
                return new PSAnswer { Result = (int)VaslResult.Success, Status = (int)VaslTransactionStatus.Canceled, Comment = "Pay failed: Check response is null" };
            }

            if (checkResp.Code != "0")
            {
                _logger.LogWarning("Check failed for transferOperationId: {TransferOperationId}, Code: {Code}, Message: {Message}", transferOperationId, checkResp.Code, checkResp.Message);
                await _cache.RemoveAsync(redisKey);
                return new PSAnswer { Result = (int)VaslResult.Success, Status = (int)VaslTransactionStatus.Canceled, Comment = $"Pay failed: {checkResp.Message}" };
            }

            var payRequest = new PayRequest
            {
                TransferDateTime = formattedDateTime,
                Transfer = new PayTransfer
                {
                    MinRate = checkResp.Data?.Transfer.MinRate ?? 0,
                    Currencies = checkResp.Data?.Transfer.Currencies ?? "RUB_RUB",
                    Scale = checkResp.Data?.Transfer.Scale ?? 1,
                    SenderBank = new SenderBank
                    {
                        OriginalAmount = checkResp.Data?.Transfer.SenderBank.OriginalAmount ?? 0,
                        CommissionAmount = checkResp.Data?.Transfer.SenderBank.CommissionAmount ?? 0,
                        FlatCommissionAmount = checkResp.Data?.Transfer.SenderBank.FlatCommissionAmount ?? 0,
                        DebitAmount = checkResp.Data?.Transfer.SenderBank.DebitAmount ?? 0,
                        Currency = checkResp.Data?.Transfer.SenderBank.Currency ?? "RUB"
                    },
                    RecipientBank = new RecipientBank
                    {
                        CreditAmount = checkResp.Data?.Transfer.RecipientBank.CreditAmount ?? 0,
                        Currency = checkResp.Data?.Transfer.RecipientBank.Currency ?? "RUB"
                    }
                },
                ServiceId = psRequest.ServiceId,
                TransferOperationId = transferOperationIdGuid,
                VtbOperationId = vtbOperationId
            };

            ApiEnvelope<PayResponse>? resp = null;
            resp = await _VTB.PaymentAsync(payRequest, ct);

            var cacheObject = new CacheObject
            {
                TransferOperationId = transferOperationIdGuid,
                VtbOperationId = vtbOperationId,
                CheckResponse = checkResp.Data,
                ServiceId = psRequest.ServiceId,
                PayResponse = resp.Data
            };
            await _cache.SetAsync(redisKey, cacheObject, TimeSpan.FromSeconds(_options.ExpireRedisCacheTimeSeconds));
            await _cache.SetAsync(redisKeyForPhone, senderNumber, TimeSpan.FromSeconds(_options.ExpireRedisCacheTimeSeconds));

            // Если VTB вернул R300 — ставим задачу на повторный вызов phone/pay в фоне.
            // Храним список ключей для повтора в ключе "pending_retries" (JSON array).
            if (resp is null ||resp?.Code == "R300")
            {
                for(int i = 0; i < 10; i++)
                {
                    try
                    {
                        var pending = await _cache.GetAsync<List<string>>(pendingKey) ?? new List<string>();
                        if (!pending.Contains(redisKey))
                        {
                            pending.Add(redisKey);
                            await _cache.SetAsync(pendingKey, pending, TimeSpan.FromSeconds(_options.ExpireRedisCacheTimeSeconds));
                            return new PSAnswer { Result = (int)VaslResult.Success, Status = (int)VaslTransactionStatus.InProcess, Comment = "Payment was enqueued for retry" };
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to enqueue retry for redisKey {RedisKey}", redisKey);
                    }
                }
            }

            response.Comment = $"Code = {resp?.Code} Message = {resp?.Message}";

            // Pay всегда сообщает «принят / в обработке» (result=1, status=1); финальный статус —
            // через /checkpaymentstatus. Дубликат по payment_id тоже принимается (result=1).
            response.Result = (int)ResultType.Success;
            if (resp?.Code == "0" || resp?.Code == "AR1007")
            {
                if (resp?.Code == "0" && string.IsNullOrEmpty(resp?.Data?.VtbOperationId.ToString()))
                {
                    _logger.LogWarning("Missing VtbOperationId");
                    response.Status = (int)VaslTransactionStatus.Canceled;
                    _logger.LogError("CheckAccount | Return Response from phone/pay : {Response}", JsonSerializer.Serialize(resp));
                    await _cache.RemoveAsync(redisKey);
                    await _cache.RemoveAsync(redisKeyForPhone);
                    return response;
                }
                response.Status = (int)VaslTransactionStatus.InProcess;
                cacheObject.PayCompleted = true;
                await _cache.SetAsync(redisKey, cacheObject, TimeSpan.FromSeconds(_options.ExpireRedisCacheTimeSeconds));
                return response;
            }
            else
            {
                response.Status = (int)VaslTransactionStatus.Canceled;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning($"Something went wrong. Exception message: {ex.Message}");
            response.Status = (int)VaslTransactionStatus.Canceled;
            _logger.LogError("CheckAccount | Return Response from phone/pay : {Response}", ex);
        }
        await _cache.RemoveAsync(redisKey);
        await _cache.RemoveAsync(redisKeyForPhone);
        return response;
    }

    public async Task<PSAnswer> CheckPaymentStatusAsync(RecivePayModel psRequest, CancellationToken ct = default)
    {
        // Получение transferOperationId и vtbOperationId из редиса, используя ключ, сформированный из CallsigNumber и PhoneNumber
        var redisKeyForPhone = psRequest.Id.ToString();
        var senderNumber = await _cache.GetAsync<string>(redisKeyForPhone);
        var redisKey = $"{psRequest.CallsigNumber}_{senderNumber}";

        var cache = await _cache.GetAsync<CacheObject>(redisKey);
        if (cache == null || cache.TransferOperationId == Guid.Empty || string.IsNullOrEmpty(cache.VtbOperationId))
        {
            _logger.LogWarning("CheckPaymentStatus failed. Could not retrieve TransferOperationId or VtbOperationId from cache.");
            return new PSAnswer { Result = (int)VaslResult.Success, Status = (int)VaslTransactionStatus.Canceled, Comment = "CheckPaymentStatus failed. Could not retrieve TransferOperationId or VtbOperationId from cache." };
        }

        if (!cache.PayCompleted)
        {
            _logger.LogWarning("Payment is not completed yet. CheckPaymentStatus returns status PENDING. Cache: {RedisKey}.", redisKey);
            return new PSAnswer { Result = (int)VaslResult.Success, Status = (int)VaslTransactionStatus.InProcess, Comment = "Payment is not completed. We retry the process." };
        }

        var transferOperationId = cache.TransferOperationId.ToString();
        var vtbOperationId = cache.VtbOperationId;

        var response = new PSAnswer();
        if (!Guid.TryParse(transferOperationId, out Guid transferOperationIdGuid))
        {
            _logger.LogWarning("Transactionstatus process failed before phone/status operation. Invalid transferOperationId");
            await _cache.RemoveAsync(redisKey);
            await _cache.RemoveAsync(redisKeyForPhone);
            return new PSAnswer { Result = (int)VaslResult.Success, Status = (int)VaslTransactionStatus.Canceled, Comment = "Invalid transferOperationId" };
        }

        try
        {
            var reqQuery = new StatusQuery
            {
                ServiceId = psRequest.ServiceId,
                TransferOperationId = transferOperationIdGuid,
                VtbOperationId = vtbOperationId,
            };
            var resp = await _VTB.StateAsync(reqQuery, ct);

            if (resp == null || (resp.Code != "0" && resp.Code != "R300"))
            {
                response.Result = (int)VaslResult.Fail;
                response.Status = (int)VaslTransactionStatus.Canceled;
                response.Comment = resp?.Message ?? "No response found from phone/status";
                await _cache.RemoveAsync(redisKey);
                await _cache.RemoveAsync(redisKeyForPhone);
                return response;
            }

            if (resp.Code == "R300")
            {
                response.Result = (int)VaslResult.Success;
                response.Status = (int)VaslTransactionStatus.InProcess;
                response.Comment = $"{resp.Message}. We retry the process.";
            } else
                switch (resp.Data?.Transfer.DebitTransaction.Status)
                {
                    case "PREPARED_AND_HOLD":  // Операция списания со счёта Банка-партнера в счёт банка ВТБ создана, средства банка-получателя захолдированы 
                    case "EXECUTE_IN_PROCESS": // Операция списания со счёта Банка-партнера в счёт банка ВТБ выполняется на стороне банка ВТБ
                        response.Status = (int)VaslTransactionStatus.InProcess;
                        break;
                    case "EXECUTE_SUCCESS":    // Операция списания со счёта Банка-партнера в счёт банка ВТБ выполнена на стороне банка ВТБ
                        response.Status = (int)VaslTransactionStatus.Success;
                        await _cache.RemoveAsync(redisKey);
                        await _cache.RemoveAsync(redisKeyForPhone);
                        break;
                    case "EXECUTE_ERROR":      // Операция списания со счёта Банка-партнера в счёт банка ВТБ отменена на стороне банка ВТБ
                    default:
                        response.Status = (int)VaslTransactionStatus.Canceled;
                        await _cache.RemoveAsync(redisKey);
                        await _cache.RemoveAsync(redisKeyForPhone);
                        break;
                }
            {
                response.PartnerTransactionId = resp.Data?.Transfer.CreditTransaction.TransactionId;
                response.Result = (int)VaslResult.Success;
                response.Comment = resp.Message;
            }
        }
        catch(Exception ex)
        {
            response.Status = (int)VaslTransactionStatus.InProcess;
            response.Result = (int)VaslResult.Success;
            response.Comment = $"{ex.Message}. We retry the process.";
        }

        return response;
    }

    public Task<GetPartnerBalanceResult> GetBalanceAsync(RecivePayModel request, CancellationToken ct = default)
    {
        // VTB API не предоставляет баланс партнёра.
        _logger.LogWarning("getbalance не поддерживается VTB API");
        return Task.FromResult(new GetPartnerBalanceResult());
    }
}

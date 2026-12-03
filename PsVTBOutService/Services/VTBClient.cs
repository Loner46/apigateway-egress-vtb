using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using PsVTBOutService.Configuration;
using PsVTBOutService.Models.Check;
using PsVTBOutService.Models.Common;
using PsVTBOutService.Models.Pay;
using PsVTBOutService.Models.Search;
using PsVTBOutService.Models.Status;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PsVTBOutService.Services;

public interface IVTBClient
{
    Task<ApiEnvelope<SearchResponse>> SearchAsync(SearchRequest request, CancellationToken ct = default);
    Task<ApiEnvelope<CheckResponse>> CheckAsync(CheckRequest request, CancellationToken ct = default);
    Task<ApiEnvelope<PayResponse>> PaymentAsync(PayRequest request, CancellationToken ct = default);
    Task<ApiEnvelope<StatusResponse>> StateAsync(StatusQuery reqQuery, CancellationToken ct = default);
}


public sealed class VTBClient : IVTBClient
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient _http;
    private readonly VTBOptions _options;
    private readonly ILogger<VTBClient> _logger;
    private readonly IVTBTokenService _tokenService;
    public VTBClient(HttpClient http, IOptions<VTBOptions> options, ILogger<VTBClient> logger, IVTBTokenService tokenService)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
        _tokenService = tokenService;
    }

    public Task<ApiEnvelope<SearchResponse>> SearchAsync(SearchRequest request, CancellationToken ct = default)
    {
        return SearchAsync($"{_options.BaseUrl}/phone/search", request, ct);
    }

    public Task<ApiEnvelope<CheckResponse>> CheckAsync(CheckRequest request, CancellationToken ct = default)
    {
        return CheckAsync($"{_options.BaseUrl}/phone/check", request, ct);
    }

    public Task<ApiEnvelope<PayResponse>> PaymentAsync(PayRequest request, CancellationToken ct = default)
    {
        return PayAsync($"{_options.BaseUrl}/phone/pay", request, ct);
    }

    public Task<ApiEnvelope<StatusResponse>> StateAsync(StatusQuery reqQuery, CancellationToken ct = default)
    {
        return StateAsync($"{_options.BaseUrl}/phone/status", reqQuery, ct);
    }

    private async Task<ApiEnvelope<SearchResponse>> SearchAsync(string path, SearchRequest request, CancellationToken ct)
    {
        var toid = request.TransferOperationId;
        return await SendAsync<SearchRequest, SearchResponse>(path, request, toid, ct);
    }
    private async Task<ApiEnvelope<CheckResponse>> CheckAsync(string path, CheckRequest request, CancellationToken ct)
    {
        var toid = request.TransferOperationId;
        return await SendAsync<CheckRequest, CheckResponse>(path, request, toid, ct);
    }
    private async Task<ApiEnvelope<PayResponse>> PayAsync(string path, PayRequest request, CancellationToken ct)
    {
        var toid = request.TransferOperationId;
        return await SendAsync<PayRequest, PayResponse>(path, request, toid, ct);
    }
    private async Task<ApiEnvelope<StatusResponse>> StateAsync(string path, StatusQuery reqQuery, CancellationToken ct)
    {
        return await GetAsync(path, reqQuery, ct);
    }

    private async Task<ApiEnvelope<TResponse>> SendAsync<TRequest, TResponse>(string path, TRequest request, Guid toid, CancellationToken ct)
    {
        var token = await _tokenService.GetAccessTokenAsync();
        var transferOperationId = toid.ToString();

        // сериализация data отдельно — подпись делаем по сериализованному `data`
        var signOptions = new JsonSerializerOptions(Json)
        {
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };
        var dataJson = JsonSerializer.Serialize(request, signOptions);
        var dataBytes = Encoding.UTF8.GetBytes(dataJson);

        bool useEncryption = _options.UseEncryption && !string.IsNullOrWhiteSpace(_options.PartnerPublicKeyPath) && !string.IsNullOrWhiteSpace(_options.BankPrivateKeyPath);

        RSA partnerPublicKey = null!;
        RSA bankPrivateKey = null!;
        var newRequest = new ApiRequestModel<TRequest>
        {
            Data = request,
        };

        if (useEncryption)
        {
            // Загружаем сертификаты (путь/пароль в настройках)
            partnerPublicKey = CryptoService.LoadPublicKey(_options.PartnerPublicKeyPath);
            bankPrivateKey = CryptoService.LoadPrivateKey(_options.BankPrivateKeyPath); 
        }

        // 2) подпись data
        var signatureBase64 = useEncryption ? CryptoService.SignData(dataBytes, bankPrivateKey) : string.Empty;

        if (useEncryption)
        {
            newRequest.Signature = signatureBase64;
        }

        var body = JsonSerializer.Serialize(newRequest, Json);
        var envelopeBytes = Encoding.UTF8.GetBytes(body);

        using var message = new HttpRequestMessage(HttpMethod.Post, path);

        message.Headers.TryAddWithoutValidation("Authorization", $"{token}");
        message.Headers.TryAddWithoutValidation("Service-Id", _options.ServiceId);
        message.Headers.TryAddWithoutValidation("X-IBM-Client-ID", _options.XIBMClientId);
        message.Headers.TryAddWithoutValidation("Transfer-Operation-Id", transferOperationId.ToString());

        // Если шифруем — создаём AES ключ/IV, шифруем тело и кладём заголовки
        if (useEncryption)
        {
            var aesKey = RandomNumberGenerator.GetBytes(32); // 32 bytes = 256 bits
            var iv = RandomNumberGenerator.GetBytes(16); // 16 bytes = 128-bit
            var cipher = CryptoService.AesEncrypt(envelopeBytes, aesKey, iv);

            var encryptedAesKeyBase64 = CryptoService.EncryptAesKeyWithRsa(aesKey, partnerPublicKey);
            var ivBase64 = Convert.ToBase64String(iv);

            // тело — base64 зашифрованных байт
            var bodyContent = Convert.ToBase64String(cipher);
            message.Content = new StringContent(bodyContent, Encoding.UTF8, "text/plain");


            message.Headers.TryAddWithoutValidation("X-AES-Key", encryptedAesKeyBase64);
            message.Headers.TryAddWithoutValidation("X-Initialization-Vector", ivBase64);
        }
        else
        {
            // без шифрования — отправляем JSON
            message.Content = new StringContent(body, Encoding.UTF8, "application/json");
        }

        _logger.LogInformation("VTB {Path} request: {Body}", path, body);
        var text = string.Empty;

        try
        {
            using var response = await _http.SendAsync(message, ct);
            // Сначала читаем raw тело (обычно base64, если зашифровано)
            var rawBody = (await response.Content.ReadAsStringAsync(ct)).Trim();
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("VTB {Path} -> HTTP {Http}, response: {Body}", path, (int)response.StatusCode, rawBody);
                return new ApiEnvelope<TResponse> { Code = response.StatusCode.ToString(), Message = rawBody };
            }

            // Проверяем заголовки ответа: зашифрован ли ответ
            if (useEncryption && response.Headers.TryGetValues("X-AES-Key", out var encKeyVals) && response.Headers.TryGetValues("X-Initialization-Vector", out var ivVals))
            {
                var encKeyB64 = encKeyVals.FirstOrDefault();
                var ivB64 = ivVals.FirstOrDefault();
                if (!string.IsNullOrEmpty(encKeyB64) && !string.IsNullOrEmpty(ivB64))
                {
                    try
                    {
                        // расшифровываем AES ключ приватным ключом банка
                        var aesKey = CryptoService.DecryptAesKeyWithRsa(encKeyB64, bankPrivateKey);
                        var iv = Convert.FromBase64String(ivB64);
                        var cipherBytes = Convert.FromBase64String(rawBody);
                        var plain = CryptoService.AesDecrypt(cipherBytes, aesKey, iv);
                        text = Encoding.UTF8.GetString(plain);

                        // проверить подпись: парсим JSON и проверяем data подпись полем body.signature
                        using var doc = JsonDocument.Parse(text);
                        var root = doc.RootElement;
                        if (root.TryGetProperty("data", out var dataElem) && root.TryGetProperty("body", out var bodyElem))
                        {
                            var signedDataJson = JsonSerializer.Serialize(dataElem, Json);
                            var signature = bodyElem.GetProperty("signature").GetString() ?? string.Empty;
                            var verified = CryptoService.VerifySignature(Encoding.UTF8.GetBytes(signedDataJson), signature, partnerPublicKey);
                            if (!verified)
                            {
                                _logger.LogWarning("Signature verification failed for response from {Path}", path);
                                return new ApiEnvelope<TResponse> { Code = "R310", Message = "Signature verification failed" };
                            }
                        }

                        _logger.LogInformation("VTB {Path} -> HTTP {Http}: [DECRYPTED JSON] response: {Body}", path, (int)response.StatusCode, text);
                        var parsed = JsonSerializer.Deserialize<ApiEnvelope<TResponse>>(text, Json);
                        if (parsed is not null) return parsed;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Crypto error while processing response from VTB");
                        return new ApiEnvelope<TResponse> { Code = "R320", Message = $"Crypto error: {ex.Message}" };
                    }
                }
            }

            // fallback: нешифрованный ответ (JSON)
            text = rawBody;
            _logger.LogInformation("VTB {Path} -> HTTP {Http}, response: {Body}", path, (int)response.StatusCode, text);
            var parsedPlain = JsonSerializer.Deserialize<ApiEnvelope<TResponse>>(text, Json);
            if (parsedPlain is not null) return parsedPlain;
        }
        catch (TaskCanceledException ex)
        {
            // Distinguish between explicit cancellation (caller) and timeout/internal cancellation
            if (ct.IsCancellationRequested)
            {
                _logger.LogInformation(ex, "VTB {Path}: request cancelled by caller", path);
                return new ApiEnvelope<TResponse> { Code = "CANCELLED", Message = "Request cancelled" };
            }

            _logger.LogWarning(ex, "VTB {Path}: request timed out or was cancelled by HttpClient", path);
            return new ApiEnvelope<TResponse> { Code = "R300", Message = "Request timed out or cancelled" };
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "VTB {Path}: не удалось разобрать ответ", path);
            text = ex.Message;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "VTB {Path}: ошибка при отправке запроса", path);
            text = ex.Message;
        }

        // не-JSON ответ (напр. 404 page not found) — считаем терминальной ошибкой
        return new ApiEnvelope<TResponse>
        {
            Code = "R300",
            Message = text
        };
    }
    private async Task<ApiEnvelope<StatusResponse>> GetAsync(string path, StatusQuery reqQuery, CancellationToken ct)
    {
        var token = await _tokenService.GetAccessTokenAsync();
        var text = string.Empty;
        var queryParams = new Dictionary<string, string?>
        {
            { "serviceId", reqQuery.ServiceId },
            { "transferOperationId", reqQuery.TransferOperationId.ToString() },
            { "vtbOperationId", reqQuery.VtbOperationId }
        };
        string urlWithQuery = QueryHelpers.AddQueryString(path, queryParams);

        using var content = new FormUrlEncodedContent(queryParams);

        var request = new HttpRequestMessage(HttpMethod.Get, urlWithQuery);
        request.Headers.TryAddWithoutValidation("Authorization", $"{token}");
        request.Headers.TryAddWithoutValidation("Service-Id", _options.ServiceId);
        request.Headers.TryAddWithoutValidation("X-IBM-Client-ID", _options.XIBMClientId);
        request.Headers.TryAddWithoutValidation("Transfer-Operation-Id", reqQuery.TransferOperationId.ToString());

        try
        {
            using var response = await _http.SendAsync(request, ct);
            var raw = (await response.Content.ReadAsStringAsync(ct)).Trim();

            // Проверяем: есть ли заголовки X-AES-Key и X-Initialization-Vector и включена ли шифровка в настройках
            if (_options.UseEncryption &&
                response.Headers.TryGetValues("X-AES-Key", out var encKeyVals) &&
                response.Headers.TryGetValues("X-Initialization-Vector", out var ivVals) &&
                encKeyVals.Any() && ivVals.Any())
            {
                try
                {
                    // загружаем сертификаты партнёра (приватный) и банка (публичный)
                    var partnerCert = CryptoService.LoadPublicKey(_options.PartnerPublicKeyPath);
                    var bankCert = CryptoService.LoadPrivateKey(_options.BankPrivateKeyPath);

                    var encKeyB64 = encKeyVals.First();
                    var ivB64 = ivVals.First();

                    var aesKey = CryptoService.DecryptAesKeyWithRsa(encKeyB64, partnerCert);
                    var iv = Convert.FromBase64String(ivB64);

                    var cipherBytes = Convert.FromBase64String(raw);
                    var plainBytes = CryptoService.AesDecrypt(cipherBytes, aesKey, iv);
                    text = Encoding.UTF8.GetString(plainBytes);

                    // Проверка подписи: ожидаем структуру { data: ..., body: { signature: "..." } }
                    using var doc = JsonDocument.Parse(text);
                    var root = doc.RootElement;
                    if (root.TryGetProperty("data", out var dataElem) && root.TryGetProperty("body", out var bodyElem))
                    {
                        string signature = bodyElem.TryGetProperty("signature", out var s) ? s.GetString() ?? string.Empty : string.Empty;
                        var dataJson = JsonSerializer.Serialize(dataElem, Json);
                        var verified = CryptoService.VerifySignature(Encoding.UTF8.GetBytes(dataJson), signature, bankCert);
                        if (!verified)
                        {
                            _logger.LogWarning("Signature verification failed for GET response from {Path}", path);
                            return new ApiEnvelope<StatusResponse> { Code = "R310", Message = "Signature verification failed" };
                        }
                    }

                    _logger.LogInformation("VTB {Path} -> HTTP {Http}: [DECRYPTED JSON]: {text}", path, (int)response.StatusCode, text);
                    var parsed = JsonSerializer.Deserialize<ApiEnvelope<StatusResponse>>(text, Json);
                    if (parsed is not null) return parsed;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Crypto error while processing GET response from VTB");
                    return new ApiEnvelope<StatusResponse> { Code = "R320", Message = $"Crypto error: {ex.Message}" };
                }
            }

            // fallback: обычный нешифрованный JSON ответ
            text = raw;
            _logger.LogInformation("VTB Path:{Path} -> HTTP {Http}, response: {Body}", path, (int)response.StatusCode, text);
            var parsedPlain = JsonSerializer.Deserialize<ApiEnvelope<StatusResponse>>(text, Json);
            if (parsedPlain is not null) return parsedPlain;
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "VTB {Path}: не удалось разобрать ответ", path);
            text = ex.Message;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "VTB {Path}: ошибка при отправке запроса", path);
            text = ex.Message;
        }

        // не-JSON ответ (напр. 404 page not found) — считаем терминальной ошибкой
        return new ApiEnvelope<StatusResponse>
        {
            Code = "R300",
            Message = text
        };
    }
}
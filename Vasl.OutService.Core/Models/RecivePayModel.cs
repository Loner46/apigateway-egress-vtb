using System.Text.Json.Serialization;
using Vasl.OutService.Core.Serialization;

namespace Vasl.OutService.Core.Models;

/// <summary>
/// Входящий запрос от Core (Vasl) для методов checkaccount / pay / checkpaymentstatus / getbalance.
/// Соответствует протоколу Vasl API.
/// </summary>
public sealed class RecivePayModel
{
    /// <summary>Id транзакции на стороне партнёра. Некоторые партнёры присылают его числом.</summary>
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string Id { get; set; } = string.Empty;

    /// <summary>Сумма пополнения.</summary>
    public decimal Amount { get; set; }

    /// <summary>Курс за текущий день.</summary>
    public decimal CurrencyValue { get; set; }

    /// <summary>Id сервиса на стороне Vasl.</summary>
    public string ServiceId { get; set; }

    /// <summary>Номер телефона или карты получателя.</summary>
    public string CallsigNumber { get; set; } = string.Empty;

    /// <summary>Id партнёра на стороне Vasl.</summary>
    public int PartnerId { get; set; }

    /// <summary>API-ключ: MD5(secret_key + partnerId), для pay — MD5(secret_key + partnerId + id).</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Дополнительные параметры (PercentAmount, TotalAmount, PhoneNumber, FIO и т.д.).</summary>
    public List<Params> Params { get; set; } = new();
}

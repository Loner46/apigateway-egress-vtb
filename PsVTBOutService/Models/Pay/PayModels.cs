using PsVTBOutService.Services.JsonConverters;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace PsVTBOutService.Models.Pay;

public sealed class PayRequest
{
    [Required]

    [JsonPropertyName("transferDateTime")]
    public string TransferDateTime { get; init; }

    [Required]
    [JsonPropertyName("transfer")]
    public PayTransfer Transfer { get; init; } = new();

    [Required]
    [JsonPropertyName("serviceId")]
    public string ServiceId { get; init; } = string.Empty;

    [Required]
    [JsonPropertyName("transferOperationId")]
    public Guid TransferOperationId { get; init; }

    [Required]
    [JsonPropertyName("vtbOperationId")]
    public string VtbOperationId { get; init; } = string.Empty;
}

public sealed class PayTransfer
{
    [Required]
    [JsonPropertyName("minRate")]
    [JsonConverter(typeof(FourDecimalPlacesConverter))]
    public decimal MinRate { get; init; }

    [Required]
    [JsonPropertyName("currencies")]
    public string Currencies { get; init; } = string.Empty;

    [Required]
    [JsonPropertyName("scale")]
    public int Scale { get; init; }

    [Required]
    [JsonPropertyName("senderBank")]
    public SenderBank SenderBank { get; init; } = new();

    [Required]
    [JsonPropertyName("recipientBank")]
    public RecipientBank RecipientBank { get; init; } = new();
}

public sealed class SenderBank
{
    [Required]
    [JsonPropertyName("originalAmount")]
    [JsonConverter(typeof(TwoDecimalPlacesConverter))]
    public decimal OriginalAmount { get; init; }

    [Required]
    [JsonPropertyName("commissionAmount")]
    [JsonConverter(typeof(TwoDecimalPlacesConverter))]
    public decimal CommissionAmount { get; init; }

    [Required]
    [JsonPropertyName("flatCommissionAmount")]
    [JsonConverter(typeof(TwoDecimalPlacesConverter))]
    public decimal FlatCommissionAmount { get; init; }

    [Required]
    [JsonPropertyName("debitAmount")]
    [JsonConverter(typeof(TwoDecimalPlacesConverter))]
    public decimal DebitAmount { get; init; }

    [Required]
    [JsonPropertyName("currency")]
    public string Currency { get; init; } = string.Empty;
}

public sealed class RecipientBank
{
    [Required]
    [JsonPropertyName("creditAmount")]
    [JsonConverter(typeof(TwoDecimalPlacesConverter))]
    public decimal CreditAmount { get; init; }

    [Required]
    [JsonPropertyName("currency")]
    public string Currency { get; init; } = string.Empty;
}

public sealed class PayResponse
{
    public PayTransferResponse Transfer { get; init; } = new();
    [JsonPropertyName("transferOperationId")]
    public Guid TransferOperationId { get; init; }
    [JsonPropertyName("vtbOperationId")]
    public string VtbOperationId { get; init; } = string.Empty;
}

public sealed class PayTransferResponse
{
    [JsonPropertyName("vtbRegistrationDateTime")]
    public DateTime VtbRegistrationDateTime { get; init; }
}

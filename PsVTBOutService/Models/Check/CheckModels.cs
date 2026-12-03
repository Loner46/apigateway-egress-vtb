using PsVTBOutService.Services.JsonConverters;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace PsVTBOutService.Models.Check;

public sealed class CheckRequest
{
    [Required]
    public CheckTransfer Transfer { get; init; } = new();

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

public sealed class CheckTransfer
{
    [Required]
    [JsonConverter(typeof(TwoDecimalPlacesConverter))]
    public decimal Amount { get; init; }
    [Required]
    public string Currency { get; init; } = string.Empty;
}

public sealed class CheckResponse
{
    [JsonPropertyName("transfer")]
    public CheckTransferRate Transfer { get; init; } = new();

    [JsonPropertyName("transferOperationId")]
    public Guid TransferOperationId { get; init; }

    [JsonPropertyName("vtbOperationId")]
    public string VtbOperationId { get; init; } = string.Empty;
}

public sealed class CheckTransferRate
{
    [JsonPropertyName("minRate")]
    [JsonConverter(typeof(FourDecimalPlacesConverter))]
    public decimal MinRate { get; init; }
    public string Currencies { get; init; } = string.Empty;
    public int Scale { get; init; }

    [JsonPropertyName("senderBank")]
    public SenderBankAmount SenderBank { get; init; } = new();

    [JsonPropertyName("recipientBank")]
    public RecipientBankAmount RecipientBank { get; init; } = new();
}

public sealed class SenderBankAmount
{
    [JsonPropertyName("originalAmount")]
    [JsonConverter(typeof(TwoDecimalPlacesConverter))]
    public decimal OriginalAmount { get; init; }

    [JsonPropertyName("commissionAmount")]
    [JsonConverter(typeof(TwoDecimalPlacesConverter))]
    public decimal CommissionAmount { get; init; }

    [JsonPropertyName("flatCommissionAmount")]
    [JsonConverter(typeof(TwoDecimalPlacesConverter))]
    public decimal FlatCommissionAmount { get; init; }

    [JsonPropertyName("debitAmount")]
    [JsonConverter(typeof(TwoDecimalPlacesConverter))]
    public decimal DebitAmount { get; init; }

    [JsonPropertyName("currency")]
    public string Currency { get; init; } = string.Empty;
}

public sealed class RecipientBankAmount
{
    [JsonPropertyName("creditAmount")]
    [JsonConverter(typeof(TwoDecimalPlacesConverter))]
    public decimal CreditAmount { get; init; }
    public string Currency { get; init; } = string.Empty;
}

using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace PsVTBOutService.Models.Status;

public sealed class StatusQuery
{
    [Required] public string ServiceId { get; init; } = string.Empty;
    [Required] public Guid TransferOperationId { get; init; }
    [Required] public string VtbOperationId { get; init; } = string.Empty;
}

public sealed class StatusResponse
{
    public StatusTransfer Transfer { get; init; } = new();

    [JsonPropertyName("transferOperationId")]
    public Guid TransferOperationId { get; init; }

    [JsonPropertyName("vtbOperationId")]
    public string VtbOperationId { get; init; } = string.Empty;
}

public sealed class StatusTransfer
{
    [JsonPropertyName("creditTransaction")]
    public TransactionStatus CreditTransaction { get; init; } = new();

    [JsonPropertyName("debitTransaction")]
    public TransactionStatus DebitTransaction { get; init; } = new();
}

public sealed class TransactionStatus
{
    public string Status { get; init; } = string.Empty;

    [JsonPropertyName("dateTime")]
    public DateTime? DateTime { get; init; }

    [JsonPropertyName("transactionId")]
    public string? TransactionId { get; init; }
}

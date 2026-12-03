using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace PsVTBOutService.Models.Common;

public sealed class ProtocolHeaders
{
    [JsonPropertyName("Authorization")]
    public string Authorization { get; init; } = string.Empty;

    [Required]
    [JsonPropertyName("Service-Id")]
    public string ServiceId { get; init; } = string.Empty;

    [Required]
    [JsonPropertyName("X-IBM-Client-ID")]
    public string XIBMClientId { get; init; } = string.Empty;

    [Required]
    [JsonPropertyName("Transfer-Operation-Id")]
    public Guid TransferOperationId { get; init; }

    [JsonPropertyName("X-AES-Key")]
    public string? X_AES_Key { get; init; }

    [JsonPropertyName("X-Initialization-Vector")]
    public string? X_Initialization_Vector { get; init; }
}

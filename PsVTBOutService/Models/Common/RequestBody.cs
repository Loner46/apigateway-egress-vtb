using System.Text.Json.Serialization;

namespace PsVTBOutService.Models.Common;

public sealed class ProtocolRequest<T>
{
    [JsonPropertyName("Header")]
    public ProtocolHeaders Header { get; init; } = new();

    [JsonPropertyName("Body")]
    public ProtocolBody<T> Body { get; init; } = new();
}

public sealed class ProtocolBody<T>
{
    [JsonPropertyName("data")]
    public T Data { get; init; } = default!;

    [JsonPropertyName("signature")]
    public string? Signature { get; init; }
}

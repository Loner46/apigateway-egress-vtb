using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vasl.OutService.Core.Serialization;

/// <summary>Читает string-поле, даже если партнёр прислал его как JSON-число (например, "Id":0).</summary>
public sealed class FlexibleStringConverter : JsonConverter<string>
{
    public override string Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => reader.TokenType switch
        {
            JsonTokenType.String => reader.GetString() ?? string.Empty,
            JsonTokenType.Number => Encoding.UTF8.GetString(reader.ValueSpan),
            JsonTokenType.Null => string.Empty,
            _ => throw new JsonException($"Не удалось прочитать строковое поле из токена {reader.TokenType}")
        };

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
        => writer.WriteStringValue(value);
}

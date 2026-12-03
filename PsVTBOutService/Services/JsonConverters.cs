using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PsVTBOutService.Services.JsonConverters
{
    // 2. Create the custom converter to force the formatting
    public class TwoDecimalPlacesConverter : JsonConverter<decimal>
    {
        public override decimal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            reader.GetDecimal();

        public override void Write(Utf8JsonWriter writer, decimal value, JsonSerializerOptions options) =>
            writer.WriteRawValue(value.ToString("F2", CultureInfo.InvariantCulture));
    }
    public class FourDecimalPlacesConverter : JsonConverter<decimal>
    {
        public override decimal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            reader.GetDecimal();

        public override void Write(Utf8JsonWriter writer, decimal value, JsonSerializerOptions options) =>
            // "F4" forces exactly 4 decimal places: 1650.0000
            writer.WriteRawValue(value.ToString("F4", CultureInfo.InvariantCulture));
    }
}
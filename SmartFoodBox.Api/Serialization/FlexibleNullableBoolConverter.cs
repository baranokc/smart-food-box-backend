using System.Text.Json;
using System.Text.Json.Serialization;

namespace SmartFoodBox.Api.Serialization;

/// <summary>
/// Reads a nullable boolean from JSON true/false, numeric 1/0, or the strings "true"/"false"/"1"/"0",
/// so firmware can publish either representation.
/// </summary>
public class FlexibleNullableBoolConverter : JsonConverter<bool?>
{
    public override bool? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.True:
                return true;
            case JsonTokenType.False:
                return false;
            case JsonTokenType.Null:
                return null;
            case JsonTokenType.Number when reader.TryGetInt32(out var number):
                return number != 0;
            case JsonTokenType.String:
                var text = reader.GetString()?.Trim();
                if (bool.TryParse(text, out var parsed)) return parsed;
                if (text == "1") return true;
                if (text == "0") return false;
                break;
        }

        throw new JsonException($"Cannot convert token '{reader.TokenType}' to a boolean.");
    }

    public override void Write(Utf8JsonWriter writer, bool? value, JsonSerializerOptions options)
    {
        if (value.HasValue) writer.WriteBooleanValue(value.Value);
        else writer.WriteNullValue();
    }
}

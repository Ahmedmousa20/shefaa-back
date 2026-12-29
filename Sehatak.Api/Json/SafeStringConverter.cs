using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sehatak.Api.Json;

/// <summary>PostgreSQL can't store the NUL character, so a text that has one is refused as invalid input.</summary>
public class SafeStringConverter : JsonConverter<string>
{
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String) throw new JsonException("Expected a text.");
        var text = reader.GetString();
        return text?.Contains('\0') == true ? throw new JsonException("The text has a character that can't be stored.") : text;
    }

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) => writer.WriteStringValue(value);
}

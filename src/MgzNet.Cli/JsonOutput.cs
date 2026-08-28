using System.Text.Json;
using System.Text.Json.Serialization;

namespace MgzNet.Cli;

/// <summary>JSON serialization for CLI output: enums as names, byte[] as hex (like upstream's encoder).</summary>
public static class JsonOutput
{
    public static JsonSerializerOptions Options(bool indent) => new()
    {
        WriteIndented = indent,
        Converters = { new JsonStringEnumConverter(), new HexBytesConverter() },
    };

    private sealed class HexBytesConverter : JsonConverter<byte[]>
    {
        public override byte[] Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            => Convert.FromHexString(reader.GetString() ?? "");

        public override void Write(Utf8JsonWriter writer, byte[] value, JsonSerializerOptions options)
            => writer.WriteStringValue(Convert.ToHexStringLower(value));
    }
}

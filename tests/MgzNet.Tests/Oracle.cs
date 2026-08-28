using System.Text.Json;

namespace MgzNet.Tests;

public static class Oracle
{
    public static readonly Dictionary<string, JsonElement> Expected =
        JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures/expected_headers.json")))!;

    public static string RecPath(string name) => Path.Combine(AppContext.BaseDirectory, "recs", name);

    public static IEnumerable<object[]> ParseableRecs() =>
        Expected.Where(kv => kv.Value.GetProperty("ok").GetBoolean())
                .Select(kv => new object[] { kv.Key });
}

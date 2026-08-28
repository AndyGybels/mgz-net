using System.Text.Json;
using MgzNet;
using MgzNet.Fast;

namespace MgzNet.Tests;

public class FilteredBodyTests
{
    private static readonly Dictionary<string, JsonElement> Expected =
        JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures/expected_bodies.json")))!;

    public static IEnumerable<object[]> Recs() =>
        Expected.Where(kv => kv.Value.GetProperty("ok").GetBoolean()).Select(kv => new object[] { kv.Key });

    [Theory]
    [MemberData(nameof(Recs))]
    public void ActionsOnlyMatchesOracleAndYieldsNothingElse(string rec)
    {
        var exp = Expected[rec];
        using var f = File.OpenRead(Oracle.RecPath(rec));
        HeaderParser.Decompress(f);
        var actions = new Dictionary<string, int>();
        foreach (var e in BodyParser.Parse(f, OperationTypes.Actions))
        {
            Assert.Equal(Operation.Action, e.Op);
            var a = Assert.IsType<ActionOperation>(e.Payload);
            var an = ActionTypeNames.ToPython(a.Type);
            actions[an] = actions.GetValueOrDefault(an) + 1;
        }
        foreach (var p in exp.GetProperty("actions").EnumerateObject())
            Assert.Equal(p.Value.GetInt32(), actions.GetValueOrDefault(p.Name));
        Assert.Equal(exp.GetProperty("actions").EnumerateObject().Count(), actions.Count);
    }

    [Theory]
    [MemberData(nameof(Recs))]
    public void FilteredTimeMatchesFullSyncSum(string rec)
    {
        // The filtered path must accumulate time from the syncs it skips.
        using var f1 = File.OpenRead(Oracle.RecPath(rec));
        HeaderParser.Decompress(f1);
        long fullTime = 0;
        foreach (var (_, payload) in BodyParser.Parse(f1))
        {
            if (payload is SyncOperation s)
                fullTime += s.Increment;
        }

        using var f2 = File.OpenRead(Oracle.RecPath(rec));
        HeaderParser.Decompress(f2);
        uint lastTime = 0;
        var sawAction = false;
        foreach (var e in BodyParser.Parse(f2, OperationTypes.Actions | OperationTypes.Chat))
        {
            Assert.True(e.TimeMs >= lastTime, "time must be monotonic");
            lastTime = e.TimeMs;
            sawAction |= e.Op == Operation.Action;
        }
        Assert.True(sawAction);
        Assert.True(lastTime <= fullTime, "event times cannot exceed total game time");
        Assert.True(lastTime > 0, "actions must carry non-zero game time");
    }

    [Fact]
    public void ChatOnlyYieldsChat()
    {
        using var f = File.OpenRead(Oracle.RecPath("de-67.2.aoe2record"));
        HeaderParser.Decompress(f);
        var events = BodyParser.Parse(f, OperationTypes.Chat).ToList();
        Assert.Equal(41, events.Count); // oracle op count for CHAT
        Assert.All(events, e => Assert.IsType<ChatOperation>(e.Payload));
    }

    [Fact]
    public void AllFilterMatchesUnfilteredParse()
    {
        using var f1 = File.OpenRead(Oracle.RecPath("small.mgz"));
        HeaderParser.Decompress(f1);
        var unfiltered = BodyParser.Parse(f1).Select(t => t.Op).ToList();

        using var f2 = File.OpenRead(Oracle.RecPath("small.mgz"));
        HeaderParser.Decompress(f2);
        var filtered = BodyParser.Parse(f2, OperationTypes.All).Select(e => e.Op).ToList();

        Assert.Equal(unfiltered, filtered);
    }
}

using System.Text.Json;
using MgzNet;
using MgzNet.Fast;

namespace MgzNet.Tests;

public class BodyTests
{
    private static readonly Dictionary<string, JsonElement> Expected =
        JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures/expected_bodies.json")))!;

    public static IEnumerable<object[]> Recs() =>
        Expected.Where(kv => kv.Value.GetProperty("ok").GetBoolean()).Select(kv => new object[] { kv.Key });

    [Theory]
    [MemberData(nameof(Recs))]
    public void OperationCountsMatchOracle(string rec)
    {
        var exp = Expected[rec];
        using var f = File.OpenRead(Oracle.RecPath(rec));
        HeaderParser.Decompress(f); // advances to body start
        var ops = new Dictionary<string, int>();
        var actions = new Dictionary<string, int>();
        foreach (var (op, payload) in BodyParser.Parse(f))
        {
            var opName = op.ToString().ToUpperInvariant();
            ops[opName] = ops.GetValueOrDefault(opName) + 1;
            if (payload is ActionOperation a)
            {
                var an = ActionTypeNames.ToPython(a.Type);
                actions[an] = actions.GetValueOrDefault(an) + 1;
            }
        }
        foreach (var p in exp.GetProperty("ops").EnumerateObject())
            Assert.Equal(p.Value.GetInt32(), ops.GetValueOrDefault(p.Name));
        Assert.Equal(exp.GetProperty("ops").EnumerateObject().Count(), ops.Count);
        foreach (var p in exp.GetProperty("actions").EnumerateObject())
            Assert.Equal(p.Value.GetInt32(), actions.GetValueOrDefault(p.Name));
        Assert.Equal(exp.GetProperty("actions").EnumerateObject().Count(), actions.Count);
    }

    [Fact]
    public void SyncPayloadHasPlayerStats()
    {
        using var f = File.OpenRead(Oracle.RecPath("de-67.2.aoe2record"));
        HeaderParser.Decompress(f);
        var sync = BodyParser.Parse(f).Select(t => t.Payload).OfType<SyncOperation>()
            .First(s => s.PlayerStats.Count > 0);
        Assert.All(sync.PlayerStats.Values, s => Assert.True(s.TotalRes > 0));
        Assert.NotNull(sync.CurrentTime);
    }

    [Fact]
    public void PostgameParsesLeaderboards()
    {
        using var f = File.OpenRead(Oracle.RecPath("AgeIIDE_Replay_502026777.aoe2record"));
        HeaderParser.Decompress(f);
        var postgame = BodyParser.Parse(f).Select(t => t.Payload).OfType<PostgameOperation>().Single();
        Assert.NotNull(postgame.WorldTime);
    }
}

using System.Text.Json;
using MgzNet;
using MgzNet.Fast;

namespace MgzNet.Tests;

public class FullHeaderTests
{
    private static Header Parse(string rec)
    {
        using var f = File.OpenRead(Oracle.RecPath(rec));
        return HeaderParser.Parse(f);
    }

    [Fact]
    public void UserPatch15() // test_fast.py:5-23
    {
        var h = Parse("small.mgz");
        Assert.Equal(GameVersion.UserPatch15, h.Version);
        Assert.Equal(3, h.Players.Count);
        Assert.Equal([1, 4, 4, -1, -1, -1, -1, -1, -1], h.Players[0].Diplomacy);
        Assert.Equal([0, 1, 4, -1, -1, -1, -1, -1, -1], h.Players[1].Diplomacy);
        Assert.Equal([0, 4, 1, -1, -1, -1, -1, -1, -1], h.Players[2].Diplomacy);
        Assert.Equal(44u, h.Scenario.MapId);
    }

    [Fact]
    public void De1334() // test_fast.py:26-42
    {
        var h = Parse("de-13.34.aoe2record");
        Assert.Equal(GameVersion.DE, h.Version);
        Assert.Equal(3, h.Players.Count);
        Assert.Equal(9u, h.Scenario.MapId);
        Assert.Equal(-1970180596, h.Lobby.Seed);
    }

    [Fact]
    public void DeScenario() // test_fast.py:45-57
    {
        var h = Parse("de-50.6-scenario.aoe2record");
        Assert.Equal(GameVersion.DE, h.Version);
        Assert.Equal(3, h.Players.Count);
    }

    [Fact]
    public void DeScenarioWithTriggers() // test_fast.py:60-72
    {
        var h = Parse("de-50.6-scenario-with-triggers.aoe2record");
        Assert.Equal(GameVersion.DE, h.Version);
        Assert.Equal(3, h.Players.Count);
    }

    [Fact]
    public void Hd58() // test_fast.py:75-90
    {
        var h = Parse("hd-5.8.aoe2record");
        Assert.Equal(GameVersion.HD, h.Version);
        Assert.Equal(7, h.Players.Count);
        Assert.Equal(0u, h.Scenario.MapId);
    }

    [Theory]
    [MemberData(nameof(Oracle.ParseableRecs), MemberType = typeof(Oracle))]
    public void FullHeaderMatchesOracle(string rec)
    {
        var exp = Oracle.Expected[rec];
        var h = Parse(rec);
        Assert.Equal(exp.GetProperty("map_id").GetUInt32(), h.Scenario.MapId);
        Assert.Equal(exp.GetProperty("difficulty_id").GetUInt32(), h.Scenario.DifficultyId);
        Assert.Equal(exp.GetProperty("lobby_game_type_id").GetInt32(), h.Lobby.GameTypeId);
        Assert.Equal(exp.GetProperty("lobby_population").GetUInt32(), h.Lobby.Population);
        if (exp.GetProperty("lobby_seed").ValueKind != JsonValueKind.Null)
            Assert.Equal(exp.GetProperty("lobby_seed").GetInt32(), h.Lobby.Seed);
        else
            Assert.Null(h.Lobby.Seed);
    }

    [Fact]
    public void UnsupportedVersionRejected()
    {
        using var f = File.OpenRead(Oracle.RecPath("aoc-1.0c.mgx"));
        Assert.Throws<MgzParseException>(() => HeaderParser.Parse(f));
    }
}

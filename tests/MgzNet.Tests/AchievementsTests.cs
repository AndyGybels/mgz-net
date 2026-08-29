using System.Text.Json;
using MgzNet;
using MgzNet.Analysis;
using MgzNet.Fast;

namespace MgzNet.Tests;

public class AchievementsTests
{
    private static readonly Dictionary<string, JsonElement> Expected =
        JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures/expected_achievements.json")))!;

    public static IEnumerable<object[]> Recs() => Expected.Keys.Select(k => new object[] { k });

    private static PostgameAchievements ParseAchievements(string rec)
    {
        using var f = File.OpenRead(Oracle.RecPath(rec));
        HeaderParser.Decompress(f); // header itself may be an unsupported version (up-1.4)
        var postgame = BodyParser.Parse(f, OperationTypes.Actions)
            .Select(e => e.Payload)
            .OfType<ActionOperation>()
            .Single(a => a.Type == ActionType.Postgame);
        return PostgameAchievements.Parse(postgame.Data.Bytes!);
    }

    [Theory]
    [MemberData(nameof(Recs))]
    public void MatchesPythonOracle(string rec)
    {
        var exp = Expected[rec];
        var pg = ParseAchievements(rec);

        Assert.Equal(exp.GetProperty("player_num").GetInt32(), pg.PlayerCount);
        Assert.Equal(exp.GetProperty("complete").GetBoolean(), pg.Complete);
        Assert.Equal(exp.GetProperty("duration_int").GetUInt32(), (uint)pg.Duration.TotalSeconds);
        Assert.Equal(exp.GetProperty("map_id").GetInt32(), pg.MapId);
        Assert.Equal(exp.GetProperty("population").GetInt32(), pg.Population);
        Assert.Equal(exp.GetProperty("victory_type_id").GetInt32(), pg.VictoryTypeId);

        var expPlayers = exp.GetProperty("players").EnumerateArray().ToList();
        Assert.Equal(expPlayers.Count, pg.Players.Count);
        for (var i = 0; i < expPlayers.Count; i++)
        {
            var e = expPlayers[i];
            var p = pg.Players[i];
            Assert.Equal(e.GetProperty("name").GetString(), p.Name);
            Assert.Equal(e.GetProperty("total_score").GetInt32(), p.TotalScore);
            Assert.Equal(e.GetProperty("victory").GetBoolean(), p.Victory);
            Assert.Equal(e.GetProperty("mvp").GetBoolean(), p.Mvp);
            Assert.Equal(e.GetProperty("civilization").GetInt32(), p.CivilizationId);
            Assert.Equal(e.GetProperty("team").GetInt32(), p.Team);
            Assert.Equal(e.GetProperty("mil_score").GetInt32(), p.Military.Score);
            Assert.Equal(e.GetProperty("units_killed").GetInt32(), p.Military.UnitsKilled);
            Assert.Equal(e.GetProperty("units_lost").GetInt32(), p.Military.UnitsLost);
            Assert.Equal(e.GetProperty("buildings_razed").GetInt32(), p.Military.BuildingsRazed);
            Assert.Equal(e.GetProperty("eco_score").GetInt32(), p.Economy.Score);
            Assert.Equal(e.GetProperty("food").GetUInt32(), p.Economy.FoodCollected);
            Assert.Equal(e.GetProperty("wood").GetUInt32(), p.Economy.WoodCollected);
            Assert.Equal(e.GetProperty("stone").GetUInt32(), p.Economy.StoneCollected);
            Assert.Equal(e.GetProperty("gold").GetUInt32(), p.Economy.GoldCollected);
            Assert.Equal(e.GetProperty("tribute_sent").GetInt32(), p.Economy.TributeSent);
            Assert.Equal(e.GetProperty("tech_score").GetInt32(), p.Technology.Score);
            var feudal = e.GetProperty("feudal_time").GetInt32();
            Assert.Equal(feudal < 0 ? null : TimeSpan.FromSeconds(feudal), p.Technology.FeudalTime);
            Assert.Equal(e.GetProperty("explored").GetInt32(), p.Technology.ExploredPercent);
            Assert.Equal(e.GetProperty("research_count").GetInt32(), p.Technology.ResearchCount);
            Assert.Equal(e.GetProperty("soc_score").GetInt32(), p.Society.Score);
            Assert.Equal(e.GetProperty("wonders").GetInt32(), p.Society.TotalWonders);
            Assert.Equal(e.GetProperty("castles").GetInt32(), p.Society.TotalCastles);
            Assert.Equal(e.GetProperty("relics").GetInt32(), p.Society.RelicsCaptured);
            Assert.Equal(e.GetProperty("villager_high").GetInt32(), p.Society.VillagerHigh);
        }
    }
}

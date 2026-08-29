using MgzNet;
using MgzNet.Analysis;
using MgzNet.Fast;

namespace MgzNet.Tests;

public class MatchSummaryTests
{
    private static MatchSummary Summarize(string rec)
    {
        using var f = File.OpenRead(Oracle.RecPath(rec));
        var header = HeaderParser.Parse(f);
        var events = BodyParser.Parse(f, OperationTypes.Actions | OperationTypes.Syncs);
        return MatchSummaryAnalyzer.Analyze(header, events);
    }

    [Fact]
    public void DeTeamGameSummary()
    {
        var summary = Summarize("AgeIIDE_Replay_502026777.aoe2record");
        Assert.Null(summary.Achievements); // DE recordings never carry the exact screen
        Assert.Equal(6, summary.Players.Count);
        Assert.True(summary.Duration > TimeSpan.FromMinutes(20));

        // Resigns happened, so outcome is inferable for everyone.
        Assert.All(summary.Players, p => Assert.NotNull(p.Winner));
        Assert.Contains(summary.Players, p => p.ResignedAt is not null && p.Winner == false);
        Assert.Contains(summary.Players, p => p.Winner == true);

        foreach (var p in summary.Players)
        {
            Assert.NotEmpty(p.EconomyCurve); // DE syncs provide the curve
            Assert.True(p.FinalStockpile > 0);
            Assert.Contains(p.Research, t => t.TechnologyId == 101); // everyone clicked Feudal
            Assert.True(p.TechnologySubScore > 0);
            Assert.True(p.ActionsPerMinute > 0);
            // curve is chronological
            var last = TimeSpan.MinValue;
            foreach (var point in p.EconomyCurve)
            {
                Assert.True(point.Time > last);
                last = point.Time;
            }
        }
    }

    [Fact]
    public void UserPatchSummaryIncludesExactAchievements()
    {
        var summary = Summarize("size-255.mgz");
        Assert.NotNull(summary.Achievements);
        Assert.Equal(3, summary.Achievements!.Players.Count);
        Assert.Equal(7801, summary.Achievements.Players[1].TotalScore);

        // Winner flags come from the exact achievements when present.
        var winner = summary.Players.Single(p => p.PlayerName == "[YLY]Royal9999");
        Assert.True(winner.Winner);
        var loser = summary.Players.Single(p => p.PlayerName == "[YLY]a2023111");
        Assert.False(loser.Winner);
    }

    [Fact]
    public void CastleFoundationsFeedSocietySubScore()
    {
        var summary = Summarize("AgeIIDE_Replay_502026777.aoe2record");
        var withCastle = summary.Players.Where(p => p.CastlesFounded > 0).ToList();
        Assert.NotEmpty(withCastle);
        Assert.All(withCastle, p => Assert.Equal(p.CastlesFounded * 130 + p.WondersFounded * 600,
            p.SocietySubScore, 3));
    }
}

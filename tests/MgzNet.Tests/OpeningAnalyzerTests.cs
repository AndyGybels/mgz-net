using MgzNet;
using MgzNet.Analysis;
using MgzNet.Fast;

namespace MgzNet.Tests;

public class OpeningAnalyzerTests
{
    private static IReadOnlyList<PlayerOpening> Analyze(string rec)
    {
        using var f = File.OpenRead(Oracle.RecPath(rec));
        var header = HeaderParser.Parse(f);
        return OpeningAnalyzer.Analyze(header, BodyParser.ParseActions(f));
    }

    // Labels hand-verified against the raw action timelines (unit queues,
    // building positions, age clicks) of these public pro games.
    [Theory]
    [InlineData("de-13.34.aoe2record", "MbL40C", "Drush FC into Archers")]
    [InlineData("de-13.34.aoe2record", "Rise", "Scout Rush")]
    [InlineData("de-50.4.aoe2record", "Mihai06", "Archer Rush")]
    [InlineData("de-50.4.aoe2record", "GL.JorDan_AoE", "Archer Rush")]
    [InlineData("de-62.0.aoe2record", "_LHD_xiaohai", "Drush into Skirms")]
    [InlineData("de-62.0.aoe2record", "Mars_zZ", "Archer Rush")]
    [InlineData("de-66.3.aoe2record", "TAG_Sora Kuma", "Scouts into Archers")]
    [InlineData("de-66.3.aoe2record", "GL.Hera", "Scouts into Skirms")]
    [InlineData("de-67.2.aoe2record", "OS+ | TeMo", "Scout Rush")]
    [InlineData("de-26.21.aoe2record", "FelixAldi", "Galley Rush")]
    [InlineData("AgeIIDE_Replay_502026777.aoe2record", "Oni.DauT", "Fast Castle")]
    [InlineData("AgeIIDE_Replay_502026777.aoe2record", "Oni.TheViper", "Fish Boom")]
    [InlineData("AgeIIDE_Replay_502026777.aoe2record", "Oni.Kingstone", "Scout Rush")]
    public void ClassifiesKnownGames(string rec, string playerName, string expectedLabel)
    {
        var opening = Analyze(rec).Single(p => p.PlayerName == playerName);
        Assert.Equal(expectedLabel, opening.Label);
        Assert.True(opening.Confidence >= 0.5, $"confidence {opening.Confidence}");
    }

    [Theory]
    [MemberData(nameof(Oracle.ParseableRecs), MemberType = typeof(Oracle))]
    public void AnalyzesEveryParseableRecWithoutError(string rec)
    {
        var report = Analyze(rec);
        Assert.NotEmpty(report);
        foreach (var p in report)
        {
            Assert.InRange(p.Confidence, 0.0, 1.0);
            Assert.NotEqual("", p.Label);
            Assert.True(p.PlayerNumber > 0); // Gaia excluded
            // components must be chronological and confident
            var last = TimeSpan.Zero;
            foreach (var c in p.Components)
            {
                Assert.True(c.Time >= last);
                last = c.Time;
                Assert.InRange(c.Confidence, 0.3, 1.0);
            }
        }
    }

    [Fact]
    public void AgeClickTimesAreExposed()
    {
        var mbl = Analyze("de-13.34.aoe2record").Single(p => p.PlayerName == "MbL40C");
        Assert.NotNull(mbl.FeudalClick);
        Assert.NotNull(mbl.CastleClick);
        Assert.True(mbl.FeudalClick < mbl.CastleClick);
    }

    [Fact]
    public void LegacyRecsWithoutQueueAttributionGetDiscountedConfidence()
    {
        // UserPatch queue actions carry no player id, so evidence is thinner.
        var report = Analyze("small.mgz");
        Assert.All(report, p => Assert.True(p.Confidence <= 0.61, $"{p.PlayerName}: {p.Confidence}"));
    }
}

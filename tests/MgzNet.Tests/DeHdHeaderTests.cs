using System.Text.Json;
using MgzNet;
using MgzNet.Fast;

namespace MgzNet.Tests;

public class DeHdHeaderTests
{
    private static (DeInfo? De, HdInfo? Hd) ParseThroughDeHd(string rec)
    {
        using var f = File.OpenRead(Oracle.RecPath(rec));
        var (header, _) = HeaderParser.Decompress(f);
        var (version, _, save, _) = HeaderParser.ParseVersion(header, f);
        var de = HeaderParser.ParseDe(header, version, save);
        var hd = HeaderParser.ParseHd(header, version, save);
        return (de, hd);
    }

    [Theory]
    [MemberData(nameof(Oracle.ParseableRecs), MemberType = typeof(Oracle))]
    public void DeSectionMatchesOracle(string rec)
    {
        var exp = Oracle.Expected[rec];
        var (de, _) = ParseThroughDeHd(rec);
        if (exp.GetProperty("de_guid").ValueKind == JsonValueKind.Null)
        {
            Assert.Null(de);
            return;
        }
        Assert.NotNull(de);
        Assert.Equal(exp.GetProperty("de_guid").GetString(), de!.Guid.ToString());
        Assert.Equal(exp.GetProperty("de_rated").GetBoolean(), de.Rated);
        Assert.Equal(exp.GetProperty("de_lobby").GetString(), de.Lobby);
        Assert.Equal(exp.GetProperty("de_num_players").GetInt32(), de.Players.Count);
    }
}

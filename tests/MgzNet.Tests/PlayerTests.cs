using MgzNet;
using MgzNet.Fast;

namespace MgzNet.Tests;

public class PlayerTests
{
    [Theory]
    [MemberData(nameof(Oracle.ParseableRecs), MemberType = typeof(Oracle))]
    public void PlayersMatchOracle(string rec)
    {
        var exp = Oracle.Expected[rec];
        using var f = File.OpenRead(Oracle.RecPath(rec));
        var (header, _) = HeaderParser.Decompress(f);
        var (version, _, save, _) = HeaderParser.ParseVersion(header, f);
        HeaderParser.ParseDe(header, version, save);
        HeaderParser.ParseHd(header, version, save);
        var (_, numPlayers) = HeaderParser.ParseMetadata(header, save);
        HeaderParser.ParseMap(header, version, save);
        var (players, _, _) = HeaderParser.ParsePlayers(header, numPlayers, version, save);
        var expPlayers = exp.GetProperty("players").EnumerateArray().ToList();
        Assert.Equal(expPlayers.Count, players.Count);
        for (var i = 0; i < players.Count; i++)
        {
            Assert.Equal(expPlayers[i].GetProperty("name").GetString(), players[i].NameText);
            Assert.Equal(expPlayers[i].GetProperty("civilization_id").GetInt32(), players[i].CivilizationId);
            Assert.Equal(expPlayers[i].GetProperty("color_id").GetInt32(), players[i].ColorId);
            Assert.Equal(
                expPlayers[i].GetProperty("diplomacy").EnumerateArray().Select(d => d.GetInt32()).ToList(),
                players[i].Diplomacy);
        }
    }
}

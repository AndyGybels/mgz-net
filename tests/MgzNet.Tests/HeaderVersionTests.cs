using MgzNet;
using MgzNet.Fast;

namespace MgzNet.Tests;

public class HeaderVersionTests
{
    [Theory]
    [MemberData(nameof(Oracle.ParseableRecs), MemberType = typeof(Oracle))]
    public void VersionMatchesOracle(string rec)
    {
        var exp = Oracle.Expected[rec];
        using var f = File.OpenRead(Oracle.RecPath(rec));
        var (header, _) = HeaderParser.Decompress(f);
        var (version, game, save, _) = HeaderParser.ParseVersion(header, f);
        var expectedName = exp.GetProperty("version").GetString();
        var actualName = version switch
        {
            GameVersion.DE => "DE",
            GameVersion.HD => "HD",
            GameVersion.UserPatch15 => "USERPATCH15",
            _ => version.ToString().ToUpperInvariant(),
        };
        Assert.Equal(expectedName, actualName);
        Assert.Equal(exp.GetProperty("game_version").GetString(), game);
        Assert.Equal(exp.GetProperty("save_version").GetDouble(), save, 2);
    }
}

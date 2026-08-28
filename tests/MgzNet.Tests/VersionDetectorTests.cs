using MgzNet;

namespace MgzNet.Tests;

public class VersionDetectorTests
{
    [Theory]
    [InlineData("VER 9.3", 0, 0, GameVersion.Aok)]
    [InlineData("VER 9.4", 12.97, 5, GameVersion.DE)]
    [InlineData("VER 9.4", 13.34, 5, GameVersion.DE)]
    [InlineData("VER 9.4", 12.36, 0, GameVersion.HD)]
    [InlineData("VER 9.4", 12.20, 3, GameVersion.Aoc10)]
    [InlineData("VER 9.4", 12.20, 4, GameVersion.Aoc10c)]
    [InlineData("VER 9.4", 12.20, 0, GameVersion.Aoc)]
    [InlineData("VER 9.8", 0, 0, GameVersion.UserPatch12)]
    [InlineData("VER 9.9", 0, 0, GameVersion.UserPatch13)]
    [InlineData("VER 9.A", 0, 0, GameVersion.UserPatch14Rc2)]
    [InlineData("VER 9.B", 0, 0, GameVersion.UserPatch14)]
    [InlineData("VER 9.E", 0, 0, GameVersion.UserPatch15)]
    [InlineData("VER 9.F", 0, 0, GameVersion.UserPatch15)]
    [InlineData("MCP 9.F", 0, 0, GameVersion.Mcp)]
    public void DetectsVersions(string game, double save, int log, GameVersion expected)
        => Assert.Equal(expected, VersionDetector.GetVersion(game, save, log));

    [Fact]
    public void UnsupportedVersionThrows()
        => Assert.Throws<MgzParseException>(() => VersionDetector.GetVersion("VER 1.0", 0, 1));

    [Theory]
    [InlineData(-1, 37, 37.0)]
    [InlineData(-1, 864256, 13.19)]
    [InlineData(25.02, 0, 25.02)]
    public void SaveVersion(double oldV, int newV, double expected)
        => Assert.Equal(expected, VersionDetector.GetSaveVersion(oldV, newV), 2);
}

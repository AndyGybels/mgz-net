using MgzNet;
using MgzNet.Fast;

namespace MgzNet.Tests;

public class MapMetadataTests
{
    [Theory]
    [MemberData(nameof(Oracle.ParseableRecs), MemberType = typeof(Oracle))]
    public void MetadataAndMapMatchOracle(string rec)
    {
        var exp = Oracle.Expected[rec];
        using var f = File.OpenRead(Oracle.RecPath(rec));
        var (header, _) = HeaderParser.Decompress(f);
        var (version, _, save, _) = HeaderParser.ParseVersion(header, f);
        HeaderParser.ParseDe(header, version, save);
        HeaderParser.ParseHd(header, version, save);
        var (meta, numPlayers) = HeaderParser.ParseMetadata(header, save);
        Assert.Equal(exp.GetProperty("speed").GetDouble(), Math.Round(meta.Speed, 2), 2);
        Assert.Equal(exp.GetProperty("owner_id").GetInt32(), meta.OwnerId);
        Assert.Equal(exp.GetProperty("num_players").GetInt32(), numPlayers);
        var map = HeaderParser.ParseMap(header, version, save);
        Assert.Equal(exp.GetProperty("map_dimension").GetInt32(), map.Dimension);
        Assert.Equal(exp.GetProperty("restore_time").GetUInt32(), map.RestoreTime);
        Assert.Equal(map.Dimension * map.Dimension, map.Tiles.Count);
    }
}

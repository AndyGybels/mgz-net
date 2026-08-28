namespace MgzNet.Fast;

public static partial class HeaderParser
{
    /// <summary>Parse recorded game metadata (header.py:889-927).</summary>
    internal static (Metadata Meta, int NumPlayers) ParseMetadata(ByteReader r, double save, bool skipAi = true)
    {
        var ai = r.ReadU32();
        if (ai > 0)
        {
            if (!skipAi)
                throw new MgzParseException("don't know how to parse ai", r.Pos);
            // Jump to the end of AI data: 4096 consecutive zero bytes.
            var zeros = new byte[4096];
            var aiEnd = r.Find(zeros);
            if (aiEnd < 0)
                throw new MgzParseException("could not find ai end", r.Pos);
            r.Pos = aiEnd + 4096;
        }

        // '<24xf17xhbxb'
        r.Skip(24);
        var gameSpeed = r.ReadF32();
        r.Skip(17);
        var ownerId = r.ReadI16();
        var numPlayers = r.ReadI8();
        r.Skip(1);
        var cheats = r.ReadI8();

        if (save < 61.5)
            r.Skip(60);
        else
            r.Skip(24 + numPlayers * 4);

        return (new Metadata(gameSpeed, ownerId, cheats == 1), numPlayers);
    }

    /// <summary>Parse the map section (header.py:268-316).</summary>
    internal static MapInfo ParseMap(ByteReader r, GameVersion version, double save)
    {
        if (version is GameVersion.DE)
            r.Skip(8);
        var sizeX = checked((int)r.ReadU32());
        var sizeY = checked((int)r.ReadU32());
        var zoneNum = checked((int)r.ReadU32());
        var tileNum = sizeX * sizeY;
        for (var zi = 0; zi < zoneNum; zi++)
        {
            if (version is GameVersion.DE or GameVersion.HD)
                r.Skip(2048 + tileNum * 2);
            else
                r.Skip(1275 + tileNum);
            var numFloats = checked((int)r.ReadU32());
            r.Skip(numFloats * 4);
            r.Skip(4);
        }
        var allVisible = r.ReadI8();
        r.Skip(1);

        var tiles = new List<Tile>(tileNum);
        for (var i = 0; i < tileNum; i++)
        {
            int terrainId, elevation;
            if (version is GameVersion.DE)
            {
                if (save >= 62.0)
                {
                    // '<bxxb6x'
                    terrainId = r.ReadI8();
                    r.Skip(2);
                    elevation = r.ReadI8();
                    r.Skip(6);
                }
                else
                {
                    // '<bxb6x'
                    terrainId = r.ReadI8();
                    r.Skip(1);
                    elevation = r.ReadI8();
                    r.Skip(6);
                }
            }
            else
            {
                // '<xbbx'
                r.Skip(1);
                terrainId = r.ReadI8();
                elevation = r.ReadI8();
                r.Skip(1);
            }
            tiles.Add(new Tile(terrainId, elevation));
        }

        var numData = checked((int)r.ReadU32());
        r.Skip(4);
        r.Skip(numData * 4);
        for (var i = 0; i < numData; i++)
        {
            var numObs = checked((int)r.ReadU32());
            r.Skip(numObs * 8);
        }
        var x2 = checked((int)r.ReadU32());
        var y2 = checked((int)r.ReadU32());
        r.Skip(x2 * y2 * 4);
        if (save >= 61.5)
            r.Skip(x2 * y2 * 4);
        var restoreTime = r.ReadU32();

        return new MapInfo
        {
            AllVisible = allVisible == 1,
            RestoreTime = restoreTime,
            Dimension = sizeX,
            Tiles = tiles,
        };
    }
}

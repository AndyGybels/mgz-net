namespace MgzNet.Fast;

public static partial class HeaderParser
{
    /// <summary>Parse Userpatch mod version (header.py:122-131).</summary>
    internal static ModInfo? ParseMod(ByteReader r, int numPlayers, GameVersion version)
    {
        var cur = r.Pos;
        // '<xx{num_players}x36x5xh'
        r.Skip(2 + numPlayers + 36 + 5);
        var nameLength = r.ReadI16();
        // '<{name_length + 1}xIx'
        r.Skip(nameLength + 1);
        var resources = checked((int)r.ReadU32());
        r.Skip(1);
        var values = new float[resources];
        for (var i = 0; i < resources; i++)
            values[i] = r.ReadF32();
        r.Pos = cur;
        if (version is GameVersion.UserPatch15)
        {
            var number = (int)values[198];
            var versionDigits = (number % 1000).ToString();
            return new ModInfo(number / 1000, string.Join('.', versionDigits.ToCharArray()));
        }
        return null;
    }

    /// <summary>Parse a player and their objects (header.py:134-206).</summary>
    internal static (Player Player, int Device) ParsePlayer(
        ByteReader r, int playerNumber, int numPlayers, double save)
    {
        var rep = save >= 61.5 ? numPlayers : 9;
        // '<bx{num_players}x{rep}i5xh'
        var type = r.ReadI8();
        r.Skip(1 + numPlayers);
        var diplomacy = new int[rep];
        for (var i = 0; i < rep; i++)
            diplomacy[i] = r.ReadI32();
        r.Skip(5);
        var nameLength = r.ReadI16();
        // '<{name_length - 1}s2xIx'
        var name = r.ReadBytes(nameLength - 1);
        r.Skip(2);
        var resources = checked((int)r.ReadU32());
        r.Skip(1);
        var resourcesLen = save >= 63 ? 8 : 4;
        r.Skip(resources * resourcesLen);
        // '<xff9xb3xbx'
        r.Skip(1);
        var startX = r.ReadF32();
        var startY = r.ReadF32();
        r.Skip(9);
        var civilizationId = r.ReadI8();
        r.Skip(3);
        var colorId = r.ReadI8();
        r.Skip(1);

        // Skips thousands of bytes that are not easy to parse:
        // find 0B 00 ?? 00 00 00 02 00 00 (header.py:153).
        var data = r.Data;
        var objectStart = -1;
        for (var i = r.Pos; i <= data.Length - 9; i++)
        {
            if (data[i] == 0x0B && data[i + 1] == 0x00 &&
                data[i + 3] == 0x00 && data[i + 4] == 0x00 && data[i + 5] == 0x00 &&
                data[i + 6] == 0x02 && data[i + 7] == 0x00 && data[i + 8] == 0x00)
            {
                objectStart = i;
                break;
            }
        }
        if (objectStart < 0)
            throw new MgzParseException("could not find object start", r.Pos);
        var start = objectStart + 9;

        var (objects, end) = ObjectSearch.ObjectBlock(data, start, playerNumber, 0);
        var (sleeping, end2) = ObjectSearch.ObjectBlock(data, end, playerNumber, 1);
        var (doppel, end3) = ObjectSearch.ObjectBlock(data, end2, playerNumber, 2);
        end = end3;
        if (end + 10 <= data.Length && data[end + 8] == 0x00 && data[end + 9] == 0x0B)
            end += 10;
        if (end + 2 <= data.Length && data[end] == 0x00 && data[end + 1] == 0x0B)
            end += 2;
        r.Pos = end;

        var device = 0;
        if (save >= 37)
        {
            var offset = r.Pos;
            var peek = r.ReadBytes(Math.Min(100, r.Remaining));
            device = peek[8];
            // Jump to the end of player data: 8xFF, any, 16x00, 0x0B (26 bytes).
            var playerEnd = FindPlayerEnd(peek, 0);
            if (playerEnd < 0)
            {
                // Normally the marker is 26 bytes in, but when object parsing
                // failed it can be tens of thousands of bytes away.
                offset = r.Pos;
                var rest = r.ReadBytes(r.Remaining);
                playerEnd = FindPlayerEnd(rest, 0);
                if (playerEnd < 0 && playerNumber < numPlayers - 1)
                    throw new MgzParseException("could not find player end", offset);
            }
            if (playerEnd >= 0)
                r.Pos = offset + playerEnd + 26;
        }

        var allObjects = new List<GameObject>(objects.Count + sleeping.Count + doppel.Count);
        allObjects.AddRange(objects);
        allObjects.AddRange(sleeping);
        allObjects.AddRange(doppel);

        return (new Player
        {
            Number = playerNumber,
            Type = type,
            Name = name,
            Diplomacy = diplomacy,
            CivilizationId = civilizationId,
            ColorId = colorId,
            Objects = allObjects,
            Position = new Position(startX, startY),
        }, device);
    }

    /// <summary>Find the PLAYER_END pattern (8xFF, wildcard, 16x00, 0x0B); returns match start or -1.</summary>
    private static int FindPlayerEnd(byte[] data, int start)
    {
        for (var i = start; i <= data.Length - 26; i++)
        {
            var ok = true;
            for (var j = 0; j < 8; j++)
            {
                if (data[i + j] != 0xFF)
                {
                    ok = false;
                    break;
                }
            }
            if (!ok)
                continue;
            for (var j = 9; j < 25; j++)
            {
                if (data[i + j] != 0x00)
                {
                    ok = false;
                    break;
                }
            }
            if (ok && data[i + 25] == 0x0B)
                return i;
        }
        return -1;
    }

    /// <summary>Parse all players (header.py:854-886).</summary>
    internal static (List<Player> Players, ModInfo? Mod, int Device) ParsePlayers(
        ByteReader r, int numPlayers, GameVersion version, double save)
    {
        var cur = r.Pos;
        var gaia = version is GameVersion.DE or GameVersion.HD ? "Gaia"u8 : "GAIA"u8;
        var pattern = new byte[2 + gaia.Length + 1];
        pattern[0] = 0x05;
        pattern[1] = 0x00;
        gaia.CopyTo(pattern.AsSpan(2));
        pattern[^1] = 0x00;
        var anchorAbs = r.Find(pattern, cur);
        if (anchorAbs < 0)
            throw new MgzParseException("could not find gaia anchor", cur);
        var anchor = anchorAbs - cur;
        var rev = save >= 61.5 ? 7 + numPlayers * 4 : 43;
        r.Pos = cur + anchor - numPlayers - rev;

        var mod = ParseMod(r, numPlayers, version);
        var players = new List<(Player Player, int Device)>();
        for (var number = 0; number < numPlayers; number++)
            players.Add(ParsePlayer(r, number, numPlayers, save));

        cur = r.Pos;
        ReadOnlySpan<byte> pv = save >= 61.5
            ? [0x66, 0x66, 0x06, 0x40]
            : [0x00, 0x00, 0x00, 0x40];
        var pointsVersion = r.Find(pv, cur);
        if (pointsVersion < 0)
            throw new MgzParseException("could not find points version marker", cur);
        r.Pos = pointsVersion;
        for (var pi = 0; pi < numPlayers; pi++)
        {
            r.ReadF32(); // pver
            var entries = r.ReadI32();
            r.Skip(5 + entries * 44);
            var points = r.ReadI32();
            r.Skip(8 + points * 32);
        }

        return (players.Select(p => p.Player).ToList(), mod, players[0].Device);
    }
}

using System.Buffers.Binary;

namespace MgzNet.Fast;

public static partial class HeaderParser
{
    /// <summary>Parse the scenario section (header.py:319-466).</summary>
    internal static ScenarioInfo ParseScenario(ByteReader r, int numPlayers, GameVersion version, double save)
    {
        r.ReadF32(); // scenario_version
        r.Skip(4);
        if (save >= 61.5)
        {
            r.Skip(4);
            if (save < 66.6)
                r.Skip(4);
        }
        r.Skip(16 * 256);
        r.Skip(16 * 4);
        if (save >= 66.6)
        {
            for (var i = 0; i < 16; i++)
            {
                r.Skip(8);
                Strings.DeString(r);
                Strings.DeString(r);
                r.Skip(4);
            }
        }
        if (save is >= 61.5 and < 66.6)
            r.Skip(64);
        if (save < 66.6)
        {
            for (var i = 0; i < 16; i++)
            {
                r.Skip(12);
                if (save >= 13.34)
                    r.Skip(4);
                r.Skip(4);
            }
        }
        r.Skip(1);
        r.ReadF32(); // elapsed_time
        if (version is GameVersion.DE)
            r.Skip(64);
        if (save >= 66.6)
            r.Skip(68);
        var scenarioFilename = Strings.AocString(r);
        r.Skip(24);
        var instructions = Strings.AocString(r);
        for (var i = 0; i < 9; i++)
            Strings.AocString(r);
        r.Skip(78);
        for (var i = 0; i < 16; i++)
            Strings.AocString(r);
        r.Skip(196);
        for (var i = 0; i < 16; i++)
        {
            r.Skip(24);
            if (version is GameVersion.DE or GameVersion.HD)
                r.Skip(4);
        }
        r.Skip(12672);
        if (version is GameVersion.DE)
        {
            r.Skip(196);
        }
        else
        {
            for (var i = 0; i < 16; i++)
                r.Skip(332);
        }
        if (version is GameVersion.HD)
            r.Skip(644);
        r.Skip(88);
        if (version is GameVersion.HD)
            r.Skip(16);
        var mapId = r.ReadU32();
        var difficultyId = r.ReadU32();

        // Seek past the settings block by finding a version anchor (header.py:394-424).
        // NOTE: upstream uses bytes.find(), which returns -1 when absent, and then
        // still applies the +8/+13 offset relative to the remainder start. Recent DE
        // saves (>= 67.2) rely on that fallback (-1 + 8 = 7), so replicate it exactly.
        var remainderStart = r.Pos;
        if (version is GameVersion.DE)
        {
            var settingsVersion = save switch
            {
                >= 66.3 => 4.5,
                >= 64.3 => 4.1,
                >= 63 => 3.9,
                >= 61.5 => 3.6,
                >= 37 => 3.5,
                >= 26.21 => 3.2,
                >= 26.16 => 3.0,
                >= 25.22 => 2.6,
                >= 25.06 => 2.5,
                >= 13.34 => 2.4,
                _ => 2.2,
            };
            Span<byte> anchor = stackalloc byte[8];
            BinaryPrimitives.WriteDoubleLittleEndian(anchor, settingsVersion);
            var idx = r.Find(anchor);
            var rel = idx < 0 ? -1 : idx - remainderStart;
            r.Pos = remainderStart + rel + 8;
        }
        else
        {
            ReadOnlySpan<byte> anchor = [0x9A, 0x99, 0x99, 0x99, 0x99, 0x99, 0xF9, 0x3F];
            var idx = r.Find(anchor);
            var rel = idx < 0 ? -1 : idx - remainderStart;
            r.Pos = remainderStart + rel + 13;
        }

        if (version is GameVersion.DE)
        {
            r.Skip(1);
            var nTriggers = checked((int)r.ReadU32());
            for (var ti = 0; ti < nTriggers; ti++)
            {
                r.Skip(22);
                r.Skip(4);
                Strings.IntPrefixedString(r); // description
                Strings.IntPrefixedString(r); // name
                Strings.IntPrefixedString(r); // short description
                var nEffects = checked((int)r.ReadU32());
                for (var i = 0; i < nEffects; i++)
                {
                    r.Skip(216);
                    Strings.IntPrefixedString(r); // text
                    Strings.IntPrefixedString(r); // sound
                }
                r.Skip(nEffects * 4);
                var nConditions = checked((int)r.ReadU32());
                r.Skip(nConditions * 125);
            }
            r.Skip(nTriggers * 4); // trigger list order
            r.Skip(1032); // default!
        }

        return new ScenarioInfo
        {
            MapId = mapId,
            DifficultyId = difficultyId,
            Instructions = instructions,
            ScenarioFilename = scenarioFilename,
        };
    }

    /// <summary>Parse lobby data (header.py:209-265).</summary>
    internal static LobbyInfo ParseLobby(ByteReader r, GameVersion version, double save)
    {
        if (version is GameVersion.DE)
        {
            r.Skip(5);
            if (save >= 20.06)
                r.Skip(9);
            if (save >= 26.16)
                r.Skip(5);
            if (save >= 37)
                r.Skip(8);
            if (save >= 64.3)
                r.Skip(16);
            if (save >= 66.3)
                r.Skip(1);
        }
        r.Skip(8);
        if (version is not (GameVersion.DE or GameVersion.HD))
            r.Skip(1);
        // 'I4xIIbb'
        var revealMapId = r.ReadU32();
        r.Skip(4);
        var mapSize = r.ReadU32();
        var population = r.ReadU32();
        var gameTypeId = r.ReadI8();
        var lockTeams = r.ReadI8();
        if (version is GameVersion.DE or GameVersion.HD)
        {
            r.Skip(5);
            if (save >= 13.13)
                r.Skip(4);
            if (save >= 25.22)
                r.Skip(1);
        }
        var chatCount = checked((int)r.ReadU32());
        var chat = new List<byte[]>();
        for (var i = 0; i < chatCount; i++)
        {
            var raw = r.ReadBytes(checked((int)r.ReadU32()));
            var message = TrimNulls(raw);
            if (message.Length > 0)
                chat.Add(message);
        }
        int? seed = null;
        if (version is GameVersion.DE)
            seed = r.ReadI32();
        return new LobbyInfo
        {
            RevealMapId = revealMapId,
            MapSize = mapSize,
            Population = population * (version is GameVersion.DE or GameVersion.HD ? 1u : 25u),
            GameTypeId = gameTypeId,
            LockTeams = lockTeams == 1,
            Chat = chat,
            Seed = seed,
        };
    }

    private static byte[] TrimNulls(byte[] raw)
    {
        int start = 0, end = raw.Length;
        while (start < end && raw[start] == 0)
            start++;
        while (end > start && raw[end - 1] == 0)
            end--;
        return raw[start..end];
    }

    /// <summary>Parse a recorded game header (header.py:930-982).</summary>
    public static Header Parse(Stream input)
    {
        var (header, _) = Decompress(input);
        try
        {
            var (version, game, save, log) = ParseVersion(header, input);
            if (version is not (GameVersion.UserPatch15 or GameVersion.DE or GameVersion.HD))
                throw new MgzParseException($"{version} not supported", header.Pos);
            var de = ParseDe(header, version, save);
            var hd = ParseHd(header, version, save);
            var (metadata, numPlayers) = ParseMetadata(header, save);
            var map = ParseMap(header, version, save);
            var (players, mod, device) = ParsePlayers(header, numPlayers, version, save);
            var scenario = ParseScenario(header, numPlayers, version, save);
            var lobby = ParseLobby(header, version, save);
            return new Header
            {
                Version = version,
                GameVersionString = game,
                SaveVersion = save,
                LogVersion = log,
                Players = players,
                Map = map,
                De = de,
                Hd = hd,
                UserPatchMod = de is null ? mod : null,
                Metadata = metadata,
                Scenario = scenario,
                Lobby = lobby,
                Device = device,
            };
        }
        catch (MgzParseException)
        {
            throw;
        }
        catch (Exception e)
        {
            throw new MgzParseException($"could not parse: {e.Message}", header.Pos, e);
        }
    }
}

using System.Text;

namespace MgzNet.Fast;

public static partial class HeaderParser
{
    /// <summary>Parse a DE header string block (header.py:469-477).</summary>
    private static List<string[]> StringBlock(ByteReader r)
    {
        var strings = new List<string[]>();
        while (true)
        {
            var crc = r.ReadU32();
            if (crc is > 0 and < 255)
                break;
            strings.Add(Encoding.UTF8.GetString(Strings.DeString(r)).Split(':'));
        }
        return strings;
    }

    /// <summary>Parse the DE-specific header section (header.py:480-755).</summary>
    internal static DeInfo? ParseDe(ByteReader r, GameVersion version, double save, bool skip = false)
    {
        if (version is not GameVersion.DE)
            return null;

        uint? build = null;
        if (save >= 25.22 && !skip)
            build = r.ReadU32();
        uint? timestamp = null;
        if (save >= 26.16 && !skip)
            timestamp = r.ReadU32();
        r.Skip(12);
        var dlcIds = new List<uint>();
        var dlcCount = r.ReadU32();
        for (var i = 0; i < dlcCount; i++)
            dlcIds.Add(r.ReadU32());
        r.Skip(4);
        uint difficultyId = 0;
        if (save >= 61.5)
            r.ReadU32(); // map_dimension
        else
            difficultyId = r.ReadU32();
        r.Skip(4);
        var rmsMapId = r.ReadU32();
        r.Skip(4);
        var victoryTypeId = r.ReadU32();
        var startingResourcesId = r.ReadU32();
        var startingAgeId = r.ReadU32();
        var endingAgeId = r.ReadU32();
        r.Skip(12);
        var speed = r.ReadF32();
        var treatyLength = r.ReadU32();
        var populationLimit = r.ReadU32();
        var numPlayers = r.ReadU32();
        r.Skip(14);
        if (save >= 61.5)
            difficultyId = r.ReadU8(); // header.py:529
        var randomPositions = r.ReadI8();
        var allTechnologies = r.ReadI8();
        r.Skip(1);
        var lockTeams = r.ReadI8();
        var lockSpeed = r.ReadI8();
        var multiplayer = r.ReadI8();
        var cheats = r.ReadI8();
        var recordGame = r.ReadI8();
        var animalsEnabled = r.ReadI8();
        var predatorsEnabled = r.ReadI8();
        var turboEnabled = r.ReadI8();
        var sharedExploration = r.ReadI8();
        var teamPositions = r.ReadI8();
        r.Skip(12);
        if (save >= 25.06)
            r.Skip(1);
        if (save > 50)
            r.Skip(1);

        var numPlayerEntries = save is >= 37 and < 66.3 ? (int)numPlayers : 8; // header.py:552
        var players = new List<DePlayer>();
        for (var pi = 0; pi < numPlayerEntries; pi++)
        {
            r.Skip(4);
            var colorId = r.ReadI32();
            r.Skip(2);
            var teamId = r.ReadI8();
            r.Skip(9);
            var civilizationId = r.ReadU32();
            List<uint>? customCivSelection = null;
            if (save >= 61.5)
            {
                var customCivCount = r.ReadU32();
                if (save >= 63.0 && customCivCount > 0)
                {
                    customCivSelection = new List<uint>();
                    for (var i = 0; i < customCivCount; i++)
                        customCivSelection.Add(r.ReadU32());
                }
            }
            Strings.DeString(r);
            r.Skip(1);
            var aiName = Strings.DeString(r);
            byte[]? censoredName = null;
            if (save >= 66.3)
                censoredName = Strings.DeString(r);
            var name = Strings.DeString(r);
            var type = r.ReadU32();
            var profileId = r.ReadU32();
            r.Skip(4);
            var number = r.ReadI32();
            if (save < 25.22)
                r.Skip(8);
            var preferRandom = r.ReadI8();
            r.Skip(1);
            if (save >= 25.06)
                r.Skip(8);
            if (save >= 64.3)
                r.Skip(4);
            if (save >= 67.2)
                Strings.DeString(r);

            players.Add(new DePlayer
            {
                Number = number,
                ColorId = colorId,
                TeamId = teamId,
                AiName = aiName,
                Name = name,
                CensoredName = censoredName ?? name,
                Type = type,
                ProfileId = profileId,
                CivilizationId = civilizationId,
                CustomCivSelection = customCivSelection,
                PreferRandom = preferRandom == 1,
            });
        }
        r.Skip(12);
        if (save is >= 37 and < 66.3) // header.py:610
        {
            var emptySlots = 8 - (int)numPlayers;
            for (var i = 0; i < emptySlots; i++)
            {
                if (save >= 61.5)
                    r.Skip(4);
                r.Skip(12);
                Strings.DeString(r);
                r.Skip(1);
                Strings.DeString(r);
                Strings.DeString(r);
                r.Skip(38);
                if (save >= 64.3)
                    r.Skip(4);
            }
        }
        r.Skip(4);
        var rated = r.ReadI8();
        var allowSpecs = r.ReadI8();
        var visibility = r.ReadU32();
        var hiddenCivs = r.ReadI8();
        r.Skip(1);
        var specDelay = r.ReadU32();
        r.Skip(1);
        var strings = StringBlock(r);
        r.Skip(8);
        for (var i = 0; i < 20; i++)
            strings.AddRange(StringBlock(r));
        r.Skip(4);
        if (save < 25.22)
            r.Skip(236);
        if (save >= 25.22) // header.py:645-649
        {
            r.Skip(-4);
            var l = r.ReadU32();
            r.Skip(checked((int)(l * 4)));
        }
        var unknownEntries = r.ReadU64();
        for (ulong i = 0; i < unknownEntries; i++)
        {
            r.Skip(4);
            Strings.DeString(r);
            r.Skip(4);
        }
        if (save >= 25.02)
            r.Skip(8);
        var guidBytes = r.ReadBytes(16);
        var lobby = Strings.DeString(r);
        if (save >= 25.22)
            r.Skip(8);
        var mod = Strings.DeString(r);
        r.Skip(33);
        if (save >= 20.06)
            r.Skip(1);
        if (save >= 20.16)
            r.Skip(8);
        if (save >= 25.06)
            r.Skip(21);
        if (save >= 25.22)
            r.Skip(4);
        if (save >= 26.16)
            r.Skip(8);
        if (save >= 37)
            r.Skip(3);
        if (save > 50)
            r.Skip(8);
        if (save >= 61.5)
            r.Skip(1);
        if (save >= 63)
            r.Skip(5);
        if (save >= 66.3) // header.py:696-700
        {
            var c = r.ReadU32();
            r.Skip(12);
            r.Skip(checked((int)(c * 4)));
        }
        if (!skip)
            Strings.DeString(r);
        if (save >= 67.2)
        {
            Strings.DeString(r);
            Strings.DeString(r);
        }
        r.Skip(8);
        if (!skip && save >= 37)
        {
            timestamp = r.ReadU32();
            r.ReadU32();
        }

        string? rmsModId = null;
        string? rmsFilename = null;
        foreach (var s in strings)
        {
            if (s.Length >= 4 && s[0] == "SUBSCRIBEDMODS" && s[1] == "RANDOM_MAPS")
            {
                rmsModId = s[3].Split('_')[0];
                rmsFilename = s[2];
            }
        }

        return new DeInfo
        {
            Players = players,
            Guid = new Guid(guidBytes, bigEndian: true),
            Lobby = Encoding.UTF8.GetString(lobby),
            Mod = Encoding.UTF8.GetString(mod),
            DifficultyId = difficultyId,
            VictoryTypeId = victoryTypeId,
            StartingResourcesId = startingResourcesId,
            StartingAgeId = startingAgeId > 0 ? startingAgeId - 2 : 0,
            EndingAgeId = endingAgeId > 0 ? endingAgeId - 2 : 0,
            Speed = speed,
            PopulationLimit = populationLimit,
            TreatyLength = treatyLength,
            TeamTogether = randomPositions == 0,
            AllTechnologies = allTechnologies != 0,
            LockTeams = lockTeams != 0,
            LockSpeed = lockSpeed != 0,
            Multiplayer = multiplayer != 0,
            Cheats = cheats != 0,
            RecordGame = recordGame != 0,
            AnimalsEnabled = animalsEnabled != 0,
            PredatorsEnabled = predatorsEnabled != 0,
            TurboEnabled = turboEnabled != 0,
            SharedExploration = sharedExploration != 0,
            TeamPositions = teamPositions != 0,
            Build = build,
            Timestamp = timestamp,
            SpecDelay = specDelay,
            Rated = rated == 1,
            AllowSpecs = allowSpecs != 0,
            HiddenCivs = hiddenCivs != 0,
            VisibilityId = visibility,
            RmsModId = rmsModId,
            RmsMapId = rmsMapId,
            RmsFilename = rmsFilename,
            DlcIds = dlcIds,
        };
    }

    /// <summary>Parse the HD-specific header section (header.py:758-820).</summary>
    internal static HdInfo? ParseHd(ByteReader r, GameVersion version, double save)
    {
        if (version is not GameVersion.HD || save <= 12.34)
            return null;

        r.Skip(12);
        var dlcCount = r.ReadU32();
        r.Skip(checked((int)(dlcCount * 4)));
        r.Skip(4);
        var difficultyId = r.ReadU32();
        var mapId = r.ReadU32();
        r.Skip(80);
        var players = new List<HdPlayer>();
        for (var pi = 0; pi < 8; pi++)
        {
            r.Skip(4);
            var colorId = r.ReadI32();
            r.Skip(12);
            var civilizationId = r.ReadU32();
            Strings.HdString(r);
            r.Skip(1);
            Strings.HdString(r);
            var name = Strings.HdString(r);
            r.Skip(4);
            var steamId = r.ReadU64();
            var number = r.ReadI32();
            r.Skip(8);
            if (name.Length > 0)
            {
                players.Add(new HdPlayer
                {
                    Number = number,
                    ColorId = colorId,
                    Name = name,
                    ProfileId = steamId,
                    CivilizationId = civilizationId,
                });
            }
        }
        r.Skip(26);
        Strings.HdString(r);
        r.Skip(8);
        Strings.HdString(r);
        r.Skip(8);
        Strings.HdString(r);
        r.Skip(8);
        var guidBytes = r.ReadBytes(16);
        var lobby = Strings.HdString(r);
        var mod = Strings.HdString(r);
        r.Skip(8);
        Strings.HdString(r);
        r.Skip(4);
        return new HdInfo
        {
            Players = players,
            Guid = new Guid(guidBytes, bigEndian: true),
            Lobby = Encoding.UTF8.GetString(lobby),
            Mod = Encoding.UTF8.GetString(mod),
            MapId = mapId,
            DifficultyId = difficultyId,
        };
    }
}

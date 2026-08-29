using System.Text;

namespace MgzNet.Analysis;

/// <summary>Military category of the UserPatch/HD postgame achievements.</summary>
public sealed record MilitaryStats(
    int Score, int UnitsKilled, int HitPointsKilled, int UnitsLost,
    int BuildingsRazed, int HitPointsRazed, int BuildingsLost, int UnitsConverted);

/// <summary>Economy category of the UserPatch/HD postgame achievements.</summary>
public sealed record EconomyStats(
    int Score, uint FoodCollected, uint WoodCollected, uint StoneCollected, uint GoldCollected,
    int TributeSent, int TributeReceived, int TradeGold, int RelicGold);

/// <summary>Technology category of the UserPatch/HD postgame achievements.</summary>
public sealed record TechnologyStats(
    int Score, TimeSpan? FeudalTime, TimeSpan? CastleTime, TimeSpan? ImperialTime,
    int ExploredPercent, int ResearchCount, int ResearchPercent);

/// <summary>Society category of the UserPatch/HD postgame achievements.</summary>
public sealed record SocietyStats(
    int Score, int TotalWonders, int TotalCastles, int RelicsCaptured, int VillagerHigh);

/// <summary>One player's row of the post-match statistics screen.</summary>
public sealed record PlayerAchievements
{
    public required string Name { get; init; }
    public required int TotalScore { get; init; }
    public required bool Victory { get; init; }
    public required bool Mvp { get; init; }
    public required int CivilizationId { get; init; }
    public required int ColorId { get; init; }
    public required int Team { get; init; }
    public required MilitaryStats Military { get; init; }
    public required EconomyStats Economy { get; init; }
    public required TechnologyStats Technology { get; init; }
    public required SocietyStats Society { get; init; }
}

/// <summary>
/// The exact post-match statistics screen, parsed from the UserPatch 1.4+/HD
/// postgame action (mirrors mgz/body/actions.py postgame + achievements.py).
/// Present only in recordings of games played to completion; DE recordings
/// do not contain this structure.
/// </summary>
public sealed record PostgameAchievements
{
    public required string ScenarioFilename { get; init; }
    public required int PlayerCount { get; init; }
    public required int ComputerCount { get; init; }
    public required TimeSpan Duration { get; init; }
    public required bool Complete { get; init; }
    public required int MapId { get; init; }
    public required int Population { get; init; }
    public required int VictoryTypeId { get; init; }
    public required IReadOnlyList<PlayerAchievements> Players { get; init; }

    /// <summary>Parse the raw POSTGAME action payload (ActionData.Bytes).</summary>
    public static PostgameAchievements Parse(byte[] bytes)
    {
        var r = new ByteReader(bytes);
        r.Skip(3);
        var scenarioFilename = Encoding.Latin1.GetString(r.ReadBytes(32)).TrimEnd('\0');
        int playerCount = r.ReadU8();
        int computerCount = r.ReadU8();
        r.Skip(2);
        var duration = TimeSpan.FromSeconds(r.ReadU32());
        r.Skip(1); // cheats
        var complete = r.ReadU8() != 0;
        r.Skip(2);
        r.Skip(4 + 4 + 4); // db checksum, code checksum, version
        r.Skip(1); // map size
        int mapId = r.ReadU8();
        int population = r.ReadU16();
        int victoryTypeId = r.ReadU8();
        r.Skip(2); // starting age, starting resources
        r.Skip(8); // all_techs..lock_speed flags
        r.Skip(1);

        var players = new List<PlayerAchievements>(playerCount);
        for (var i = 0; i < playerCount; i++)
        {
            var name = Encoding.Latin1.GetString(r.ReadBytes(16)).TrimEnd('\0');
            int totalScore = r.ReadU16();
            r.Skip(8 * 2); // per-category totals, redundant with the structs below
            var victory = r.ReadU8() != 0;
            int civilization = r.ReadU8();
            int colorId = r.ReadU8();
            int team = r.ReadU8();
            r.Skip(1); // ally count
            r.Skip(1); // random civ (never set)
            var mvp = r.ReadU8() != 0;
            r.Skip(3);
            r.Skip(4); // result

            var military = new MilitaryStats(
                r.ReadU16(), r.ReadU16(), r.ReadU16(), r.ReadU16(),
                r.ReadU16(), r.ReadU16(), r.ReadU16(), r.ReadU16());
            r.Skip(32);
            int ecoScore = r.ReadU16();
            r.Skip(2);
            var economy = new EconomyStats(
                ecoScore, r.ReadU32(), r.ReadU32(), r.ReadU32(), r.ReadU32(),
                r.ReadU16(), r.ReadU16(), r.ReadU16(), r.ReadU16());
            r.Skip(16);
            int techScore = r.ReadU16();
            r.Skip(2);
            var technology = new TechnologyStats(
                techScore, AgeTime(r.ReadI32()), AgeTime(r.ReadI32()), AgeTime(r.ReadI32()),
                r.ReadU8(), r.ReadU8(), r.ReadU8());
            r.Skip(1);
            int socScore = r.ReadU16();
            int wonders = r.ReadU8();
            int castles = r.ReadU8();
            int relics = r.ReadU8();
            r.Skip(1);
            int villagerHigh = r.ReadU16();
            var society = new SocietyStats(socScore, wonders, castles, relics, villagerHigh);
            r.Skip(84);

            players.Add(new PlayerAchievements
            {
                Name = name,
                TotalScore = totalScore,
                Victory = victory,
                Mvp = mvp,
                CivilizationId = civilization,
                ColorId = colorId,
                Team = team,
                Military = military,
                Economy = economy,
                Technology = technology,
                Society = society,
            });
        }

        return new PostgameAchievements
        {
            ScenarioFilename = scenarioFilename,
            PlayerCount = playerCount,
            ComputerCount = computerCount,
            Duration = duration,
            Complete = complete,
            MapId = mapId,
            Population = population,
            VictoryTypeId = victoryTypeId,
            Players = players,
        };

        static TimeSpan? AgeTime(int seconds) => seconds < 0 ? null : TimeSpan.FromSeconds(seconds);
    }
}

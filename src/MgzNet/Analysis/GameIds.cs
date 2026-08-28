namespace MgzNet.Analysis;

/// <summary>The unit, building, and technology ids the opening analyzer relies on.</summary>
internal static class GameIds
{
    // Units (train ids)
    public const int Militia = 74;
    public const int Archer = 4;
    public const int Skirmisher = 7;
    public const int ScoutCavalry = 448;
    public const int EagleScout = 751;
    public const int CamelScout = 1755;
    public const int Spearman = 93;
    public const int Villager = 83;
    public const int Galley = 539;
    public const int FishingShip = 13;
    public const int FireGalley = 1103;

    public static readonly IReadOnlySet<int> ScoutLine = new HashSet<int>
    {
        ScoutCavalry, EagleScout, CamelScout,
    };

    // Buildings
    public const int Barracks = 12;
    public const int ArcheryRange = 87;
    public const int Stable = 101;
    public const int Dock = 45;
    public const int WatchTower = 79;
    public const int Donjon = 1665;

    public static readonly IReadOnlySet<int> Towers = new HashSet<int> { WatchTower, Donjon };

    // Technologies (research ids)
    public const int FeudalAge = 101;
    public const int CastleAge = 102;
    public const int ImperialAge = 103;
    public const int ManAtArmsUpgrade = 222;
    public const int Loom = 22;

    // Age research durations (in-game seconds, standard) used to estimate completion.
    public static readonly TimeSpan FeudalResearchTime = TimeSpan.FromSeconds(130);
    public static readonly TimeSpan CastleResearchTime = TimeSpan.FromSeconds(160);
}

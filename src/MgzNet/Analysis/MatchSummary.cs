namespace MgzNet.Analysis;

/// <summary>One sample of a player's economy over time (from sync stats).</summary>
public readonly record struct ResourcePoint(TimeSpan Time, long TotalResources, uint ObjectCount);

/// <summary>A completed research with its click time.</summary>
public readonly record struct TechEvent(int TechnologyId, TimeSpan Time);

/// <summary>
/// Derived per-player match statistics. Everything here is computed
/// deterministically from the command log; quantities that would require
/// simulating the game (kills, survivors, map exploration) are absent by
/// design rather than estimated. Sub-scores use the official score formulas
/// but only their computable terms, so they undershoot the in-game screen.
/// </summary>
public sealed record PlayerSummary
{
    public required int PlayerNumber { get; init; }
    public required string PlayerName { get; init; }
    public required int CivilizationId { get; init; }

    public TimeSpan? ResignedAt { get; init; }

    /// <summary>True/false when the outcome is inferable (resigns or achievements); null otherwise.</summary>
    public bool? Winner { get; init; }

    public required IReadOnlyList<TechEvent> Research { get; init; }

    /// <summary>20% of the cost of researched techs with known costs.</summary>
    public required double TechnologySubScore { get; init; }

    /// <summary>Researched techs missing from the cost table (not scored).</summary>
    public required int UnknownTechCount { get; init; }

    /// <summary>20% of the cost of Castle and Wonder foundations placed.</summary>
    public required double SocietySubScore { get; init; }

    public required int CastlesFounded { get; init; }
    public required int WondersFounded { get; init; }

    /// <summary>Total resources sent as tribute.</summary>
    public required double TributeSent { get; init; }

    /// <summary>Economy over time from sync stats (DE recordings; empty otherwise).</summary>
    public required IReadOnlyList<ResourcePoint> EconomyCurve { get; init; }

    /// <summary>Last observed total stockpile (DE recordings).</summary>
    public long? FinalStockpile { get; init; }

    public required double ActionsPerMinute { get; init; }
}

/// <summary>Derived match statistics, plus the exact screen when the recording carries it.</summary>
public sealed record MatchSummary
{
    public required TimeSpan Duration { get; init; }
    public required IReadOnlyList<PlayerSummary> Players { get; init; }

    /// <summary>
    /// The exact post-match statistics screen — only present in UserPatch/HD
    /// recordings of completed games; always null for DE.
    /// </summary>
    public PostgameAchievements? Achievements { get; init; }
}

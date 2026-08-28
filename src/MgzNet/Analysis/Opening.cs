namespace MgzNet.Analysis;

/// <summary>Opening strategy components the analyzer can detect.</summary>
public enum OpeningType
{
    Drush,
    MenAtArms,
    ScoutRush,
    ArcherRush,
    SkirmisherRush,
    TowerRush,
    FastCastle,
    FastImperial,
    GalleyRush,
    FireGalleyRush,
    FishBoom,
}

/// <summary>One detected component of a player's opening, with its onset time.</summary>
public sealed record OpeningComponent(OpeningType Type, TimeSpan Time, double Confidence);

/// <summary>The analyzed opening of one player.</summary>
public sealed record PlayerOpening
{
    /// <summary>Player number as used in the recording's actions (1-based; 0 is Gaia).</summary>
    public required int PlayerNumber { get; init; }

    public required string PlayerName { get; init; }
    public required int CivilizationId { get; init; }

    /// <summary>
    /// Human label in community terms, e.g. "Drush FC", "Scouts into Archers",
    /// "Fast Castle", or "Unknown" when no component scored confidently.
    /// </summary>
    public required string Label { get; init; }

    /// <summary>Detected components in chronological order (may be empty).</summary>
    public required IReadOnlyList<OpeningComponent> Components { get; init; }

    /// <summary>Overall confidence in <see cref="Label"/>, 0..1.</summary>
    public required double Confidence { get; init; }

    /// <summary>Age-up click times (the player's decision, not completion).</summary>
    public TimeSpan? FeudalClick { get; init; }
    public TimeSpan? CastleClick { get; init; }
    public TimeSpan? ImperialClick { get; init; }
}

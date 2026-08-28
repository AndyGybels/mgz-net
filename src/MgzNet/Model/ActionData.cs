namespace MgzNet;

/// <summary>
/// Parsed action payload. One record covers every action type; fields not
/// present for a given action are null (mirrors the Python payload dicts).
/// </summary>
public sealed record ActionData
{
    public uint? Sequence { get; internal set; }
    public int? PlayerId { get; init; }

    /// <summary>Tribute recipient (TRIBUTE player_id_to / DE_TRIBUTE target_player_id).</summary>
    public int? PlayerIdTo { get; init; }

    public IReadOnlyList<uint>? ObjectIds { get; init; }
    public float? X { get; init; }
    public float? Y { get; init; }
    public float? XEnd { get; init; }
    public float? YEnd { get; init; }
    public long? TargetId { get; init; }
    public int? TargetType { get; init; }
    public int? ResourceId { get; init; }
    public float? Amount { get; init; }
    public float? Fee { get; init; }
    public float? Food { get; init; }
    public float? Wood { get; init; }
    public float? Stone { get; init; }
    public float? Gold { get; init; }
    public uint? BuildingId { get; init; }
    public int? UnitId { get; init; }
    public int? TechnologyId { get; init; }
    public int? StanceId { get; init; }
    public int? FormationId { get; init; }
    public int? OrderId { get; init; }
    public int? SlotId { get; init; }
    public int? CommandId { get; init; }
    public int? DiplomacyMode { get; init; }
    public float? Speed { get; init; }
    public int? Number { get; init; }
    public int? Mode { get; init; }
    public IReadOnlyList<int>? Targets { get; init; }

    /// <summary>Raw POSTGAME action payload bytes.</summary>
    public byte[]? Bytes { get; init; }
}

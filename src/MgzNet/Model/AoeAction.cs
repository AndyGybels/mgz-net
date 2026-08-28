using MgzNet.Fast;

namespace MgzNet;

/// <summary>
/// A player action in analysis-friendly shape: game time, type, and the common
/// parameters flattened out of the raw payload. Fields an action type does not
/// carry are null; <see cref="Raw"/> keeps the full payload for the rest.
/// </summary>
public sealed record AoeAction
{
    /// <summary>Elapsed game time when the action was issued.</summary>
    public required TimeSpan Time { get; init; }

    public required ActionType Type { get; init; }

    public int? PlayerId { get; init; }

    /// <summary>Map location the action points at (move/build/patrol target, etc.).</summary>
    public Position? Location { get; init; }

    /// <summary>Second endpoint for wall segments.</summary>
    public Position? LocationEnd { get; init; }

    /// <summary>Targeted object instance (attack/repair/garrison target, ...).</summary>
    public long? TargetId { get; init; }

    /// <summary>Object instances the action was issued to (selected units/buildings).</summary>
    public IReadOnlyList<uint> UnitIds { get; init; } = [];

    /// <summary>Unit type being trained (QUEUE / DE_QUEUE / MAKE).</summary>
    public int? UnitTypeId { get; init; }

    /// <summary>Building type being placed (BUILD / WALL / TOWN_BELL source).</summary>
    public uint? BuildingTypeId { get; init; }

    /// <summary>Technology being researched (RESEARCH).</summary>
    public int? TechnologyId { get; init; }

    /// <summary>
    /// Quantity for queue/market actions. Negative amounts on queue actions are
    /// cancellations (there is no separate unqueue command).
    /// </summary>
    public float? Amount { get; init; }

    public int? ResourceId { get; init; }

    /// <summary>The complete raw payload, for fields not flattened here.</summary>
    public required ActionData Raw { get; init; }

    /// <summary>Convert a body event; null for non-action events.</summary>
    public static AoeAction? FromEvent(in BodyEvent e)
    {
        if (e.Payload is not ActionOperation op)
            return null;
        var d = op.Data;
        return new AoeAction
        {
            Time = TimeSpan.FromMilliseconds(e.TimeMs),
            Type = op.Type,
            PlayerId = d.PlayerId,
            Location = d is { X: { } x, Y: { } y } ? new Position(x, y) : null,
            LocationEnd = d is { XEnd: { } xe, YEnd: { } ye } ? new Position(xe, ye) : null,
            TargetId = d.TargetId,
            UnitIds = d.ObjectIds ?? [],
            UnitTypeId = d.UnitId,
            BuildingTypeId = d.BuildingId,
            TechnologyId = d.TechnologyId,
            Amount = d.Amount,
            ResourceId = d.ResourceId,
            Raw = d,
        };
    }
}

/// <summary>Projections from body events to <see cref="AoeAction"/>.</summary>
public static class AoeActionExtensions
{
    /// <summary>Project the action events; non-action events are skipped.</summary>
    public static IEnumerable<AoeAction> ToActions(this IEnumerable<BodyEvent> events)
    {
        foreach (var e in events)
        {
            if (AoeAction.FromEvent(e) is { } action)
                yield return action;
        }
    }
}

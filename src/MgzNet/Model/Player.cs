namespace MgzNet;

/// <summary>An in-game player slot parsed from the main header player block.</summary>
public sealed record Player
{
    public required int Number { get; init; }
    public required int Type { get; init; }

    /// <summary>Raw name bytes, as stored in the recording.</summary>
    public required byte[] Name { get; init; }

    public string NameText => System.Text.Encoding.UTF8.GetString(Name);

    public required IReadOnlyList<int> Diplomacy { get; init; }
    public required int CivilizationId { get; init; }
    public required int ColorId { get; init; }
    public required IReadOnlyList<GameObject> Objects { get; init; }
    public required Position Position { get; init; }
}

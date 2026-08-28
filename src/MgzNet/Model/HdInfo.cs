namespace MgzNet;

/// <summary>HD Edition lobby player entry (mirrors parse_hd player dicts).</summary>
public sealed record HdPlayer
{
    public required int Number { get; init; }
    public required int ColorId { get; init; }
    public required byte[] Name { get; init; }
    public required ulong ProfileId { get; init; }
    public required uint CivilizationId { get; init; }

    public string NameText => System.Text.Encoding.UTF8.GetString(Name);
}

/// <summary>HD Edition header section (mirrors parse_hd output).</summary>
public sealed record HdInfo
{
    public required IReadOnlyList<HdPlayer> Players { get; init; }
    public required Guid Guid { get; init; }
    public required string Lobby { get; init; }
    public required string Mod { get; init; }
    public required uint MapId { get; init; }
    public required uint DifficultyId { get; init; }
}

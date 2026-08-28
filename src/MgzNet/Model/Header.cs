namespace MgzNet;

public readonly record struct Position(float X, float Y);

public readonly record struct GameObject(int ClassId, int ObjectId, uint InstanceId, Position Position, int Index);

public sealed record ModInfo(int Id, string VersionString);

public readonly record struct Tile(int TerrainId, int Elevation);

public sealed record MapInfo
{
    public required bool AllVisible { get; init; }
    public required uint RestoreTime { get; init; }
    public required int Dimension { get; init; }
    public required IReadOnlyList<Tile> Tiles { get; init; }
}

public sealed record ScenarioInfo
{
    public required uint MapId { get; init; }
    public required uint DifficultyId { get; init; }
    public required byte[] Instructions { get; init; }
    public required byte[] ScenarioFilename { get; init; }
}

public sealed record LobbyInfo
{
    public required uint RevealMapId { get; init; }
    public required uint MapSize { get; init; }
    public required uint Population { get; init; }
    public required int GameTypeId { get; init; }
    public required bool LockTeams { get; init; }
    public required IReadOnlyList<byte[]> Chat { get; init; }
    public int? Seed { get; init; }
}

public sealed record Metadata(float Speed, short OwnerId, bool Cheats);

/// <summary>Parsed recorded-game header (mirrors mgz.fast.header.parse output).</summary>
public sealed record Header
{
    public required GameVersion Version { get; init; }

    /// <summary>Raw version string from the header, e.g. "VER 9.4".</summary>
    public required string GameVersionString { get; init; }

    public required double SaveVersion { get; init; }
    public required int LogVersion { get; init; }
    public required IReadOnlyList<Player> Players { get; init; }
    public required MapInfo Map { get; init; }
    public DeInfo? De { get; init; }
    public HdInfo? Hd { get; init; }

    /// <summary>UserPatch 1.5 mod info (Python's 'mod' field when no DE section).</summary>
    public ModInfo? UserPatchMod { get; init; }

    public required Metadata Metadata { get; init; }
    public required ScenarioInfo Scenario { get; init; }
    public required LobbyInfo Lobby { get; init; }
    public required int Device { get; init; }
}

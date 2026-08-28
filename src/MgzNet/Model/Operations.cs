using MgzNet.Fast;

namespace MgzNet;

/// <summary>Base type for parsed body operations.</summary>
public abstract record BodyOperation;

public readonly record struct SyncPlayerStats(uint TotalRes, uint DpObjCount, uint DpObjTtl, uint ObjCount);

public sealed record SyncOperation(
    uint Increment,
    long? Checksum,
    uint? CurrentTime,
    IReadOnlyDictionary<uint, SyncPlayerStats> PlayerStats) : BodyOperation;

public sealed record ViewlockOperation(float X, float Y) : BodyOperation;

public sealed record ChatOperation(byte[] Message) : BodyOperation;

public sealed record ActionOperation(ActionType Type, ActionData Data) : BodyOperation;

public sealed record SaveOperation : BodyOperation;

public readonly record struct LeaderboardPlayer(int Number, int Rank, int Rating);

public sealed record Leaderboard(uint Id, IReadOnlyList<LeaderboardPlayer> Players);

public sealed record PostgameOperation(uint? WorldTime, IReadOnlyList<Leaderboard> Leaderboards) : BodyOperation;

/// <summary>Selects which body operations a filtered parse materializes and yields.</summary>
[Flags]
public enum OperationTypes
{
    None = 0,
    Actions = 1 << 0,
    Syncs = 1 << 1,
    Viewlocks = 1 << 2,
    Chat = 1 << 3,
    Postgame = 1 << 4,
    Saves = 1 << 5,
    All = Actions | Syncs | Viewlocks | Chat | Postgame | Saves,
}

/// <summary>
/// One event from a filtered body parse. <see cref="TimeMs"/> is the elapsed
/// game time in milliseconds (the running sum of sync increments, accumulated
/// even when syncs themselves are filtered out).
/// </summary>
public readonly record struct BodyEvent(Operation Op, BodyOperation? Payload, uint TimeMs);

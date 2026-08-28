using MgzNet.Fast;

namespace MgzNet;

/// <summary>Base type for parsed body operations.</summary>
public abstract record BodyOperation;

public sealed record SyncPlayerStats(uint TotalRes, uint DpObjCount, uint DpObjTtl, uint ObjCount);

public sealed record SyncOperation(
    uint Increment,
    long? Checksum,
    uint? CurrentTime,
    IReadOnlyDictionary<uint, SyncPlayerStats> PlayerStats) : BodyOperation;

public sealed record ViewlockOperation(float X, float Y) : BodyOperation;

public sealed record ChatOperation(byte[] Message) : BodyOperation;

public sealed record ActionOperation(ActionType Type, ActionData Data) : BodyOperation;

public sealed record SaveOperation : BodyOperation;

public sealed record LeaderboardPlayer(int Number, int Rank, int Rating);

public sealed record Leaderboard(uint Id, IReadOnlyList<LeaderboardPlayer> Players);

public sealed record PostgameOperation(uint? WorldTime, IReadOnlyList<Leaderboard> Leaderboards) : BodyOperation;

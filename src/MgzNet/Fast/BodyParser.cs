using System.Buffers.Binary;

namespace MgzNet.Fast;

/// <summary>Fast recorded-game body parser (mirrors mgz/fast/__init__.py).</summary>
public static class BodyParser
{
    private const int MaxPlayers = 8;
    private const int SyncLenPerPlayer = 11;

    /// <summary>
    /// Parse body operations from <paramref name="input"/>, which must be
    /// positioned at the start of the body (e.g. after
    /// <see cref="HeaderParser.Parse"/> or Decompress). Enumeration ends at
    /// end-of-data, mirroring Python's EOFError-terminated loop.
    /// </summary>
    public static IEnumerable<(Operation Op, BodyOperation? Payload)> Parse(Stream input)
    {
        foreach (var e in Parse(input, OperationTypes.All))
            yield return (e.Op, e.Payload);
    }

    /// <summary>
    /// Filtered body parse: only the operation types in <paramref name="include"/>
    /// are materialized and yielded; everything else is skipped at raw-byte speed.
    /// Every event carries the elapsed game time (sum of sync increments), which
    /// is tracked even while syncs are filtered out.
    /// </summary>
    /// <summary>
    /// Parse only the player actions of a body, in analysis-friendly shape:
    /// each action carries its game time, location, units, and type ids.
    /// Equivalent to <c>Parse(input, OperationTypes.Actions).ToActions()</c>.
    /// </summary>
    public static IEnumerable<AoeAction> ParseActions(Stream input)
        => Parse(input, OperationTypes.Actions).ToActions();

    public static IEnumerable<BodyEvent> Parse(Stream input, OperationTypes include)
    {
        byte[] data;
        if (input.CanSeek)
        {
            // Exact-size read: one allocation, no MemoryStream growth copies.
            data = new byte[input.Length - input.Position];
            input.ReadExactly(data);
        }
        else
        {
            using var buffer = new MemoryStream();
            input.CopyTo(buffer);
            data = buffer.ToArray();
        }
        var r = new ByteReader(data);
        Meta(r);
        uint time = 0;
        while (true)
        {
            BodyEvent? result;
            try
            {
                if (r.Remaining < 4)
                    break;
                result = NextEvent(r, include, ref time);
            }
            catch (MgzParseException)
            {
                // Mirrors struct.error -> EOFError ending the Python loop.
                break;
            }
            if (result is { } e)
                yield return e;
        }
    }

    /// <summary>
    /// Consume one operation, returning an event when it passes the filter and
    /// null when it was skipped. Advances <paramref name="time"/> for every sync.
    /// </summary>
    private static BodyEvent? NextEvent(ByteReader r, OperationTypes include, ref uint time)
    {
        var opId = r.ReadU32();
        if (opId is < 1 or > 7) // Operation enum range; unknown ids take the SAVE path
        {
            var save = Save(r);
            return include.HasFlag(OperationTypes.Saves)
                ? new BodyEvent(Operation.Save, save, time)
                : null;
        }
        switch ((Operation)opId)
        {
            case Operation.Action:
                if (include.HasFlag(OperationTypes.Actions))
                    return new BodyEvent(Operation.Action, Action(r), time);
                SkipAction(r);
                return null;
            case Operation.Sync:
                if (include.HasFlag(OperationTypes.Syncs))
                {
                    var sync = Sync(r);
                    time += sync.Increment;
                    return new BodyEvent(Operation.Sync, sync, time);
                }
                time += SkipSync(r);
                return null;
            case Operation.Viewlock:
                if (include.HasFlag(OperationTypes.Viewlocks))
                    return new BodyEvent(Operation.Viewlock, Viewlock(r), time);
                r.Skip(12);
                return null;
            case Operation.Chat:
                if (include.HasFlag(OperationTypes.Chat))
                    return new BodyEvent(Operation.Chat, Chat(r), time);
                SkipChat(r);
                return null;
            case Operation.Postgame:
                if (include.HasFlag(OperationTypes.Postgame))
                    return new BodyEvent(Operation.Postgame, Postgame(r), time);
                r.Skip(r.Remaining); // postgame consumes the rest of the body
                return null;
            default:
                throw new MgzParseException("unknown data received", r.Pos);
        }
    }

    /// <summary>Consume a sync without materializing it; returns its time increment.</summary>
    private static uint SkipSync(ByteReader r)
    {
        var increment = r.ReadU32();
        var marker = r.ReadU32();
        if (marker != 0)
        {
            r.Skip(-4);
            return increment;
        }
        r.Skip(12);
        var isDe = r.ReadU32();
        if (isDe == 0)
        {
            r.Skip(8);
            return increment;
        }
        r.Skip(-16);
        r.Skip(4 * MaxPlayers * SyncLenPerPlayer + 4);
        return increment;
    }

    /// <summary>Consume an action without parsing its payload.</summary>
    private static void SkipAction(ByteReader r)
    {
        var length = checked((int)r.ReadU32());
        int actionId = r.ReadU8();
        r.Skip(length - 1);
        r.Skip(4); // sequence
        if (actionId == (int)ActionType.Postgame)
            r.Skip(r.Remaining); // UP/HD postgame action consumes the rest
    }

    /// <summary>Consume a chat message without materializing it.</summary>
    private static void SkipChat(ByteReader r)
    {
        r.Skip(4);
        var length = checked((int)r.ReadU32());
        r.Skip(length);
    }

    /// <summary>Handle log meta (mgz/fast/__init__.py:331-344).</summary>
    internal static void Meta(ByteReader r)
    {
        try
        {
            var first = r.ReadU32();
            if (first != 500) // Not AOK
                r.Skip(4);
            r.Skip(20);
            var a = r.ReadU32();
            var b = r.ReadU32();
            r.ReadU32();
            if (a != 0) // AOC 1.0x
                r.Skip(-12);
            if (b == 2) // DE
                r.Skip(-8);
        }
        catch (MgzParseException e)
        {
            throw new MgzParseException("insufficient meta received", e.Position, e);
        }
    }

    private static readonly IReadOnlyDictionary<uint, SyncPlayerStats> NoStats =
        new Dictionary<uint, SyncPlayerStats>();

    /// <summary>Handle synchronizations (mgz/fast/__init__.py:14-69).</summary>
    internal static SyncOperation Sync(ByteReader r)
    {
        var increment = r.ReadU32();
        var marker = r.ReadU32();
        if (marker != 0)
        {
            r.Skip(-4);
            return new SyncOperation(increment, null, null, NoStats);
        }
        // '<4xI4xI'
        r.Skip(4);
        var checksum = r.ReadU32();
        r.Skip(4);
        var isDe = r.ReadU32();
        if (isDe == 0)
        {
            r.Skip(8);
            return new SyncOperation(increment, checksum, null, NoStats);
        }
        r.Skip(-16);
        Span<uint> values = stackalloc uint[MaxPlayers * SyncLenPerPlayer];
        long sum = 0;
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = r.ReadU32();
            sum += values[i];
        }
        var currentTime = r.ReadU32();
        var stats = new Dictionary<uint, SyncPlayerStats>();
        for (var ptr = 0; ptr < MaxPlayers * SyncLenPerPlayer; ptr += SyncLenPerPlayer)
        {
            if (values[ptr + 1] != 0)
            {
                stats[values[ptr + 8]] = new SyncPlayerStats(
                    values[ptr + 1], values[ptr + 3], values[ptr + 4], values[ptr + 6]);
            }
        }
        return new SyncOperation(increment, sum, currentTime, stats);
    }

    /// <summary>Handle viewlocks (mgz/fast/__init__.py:72-75).</summary>
    internal static ViewlockOperation Viewlock(ByteReader r)
    {
        var x = r.ReadF32();
        var y = r.ReadF32();
        r.Skip(4);
        return new ViewlockOperation(x, y);
    }

    /// <summary>Handle chat (mgz/fast/__init__.py:270-274).</summary>
    internal static ChatOperation Chat(ByteReader r)
    {
        r.Skip(4);
        var length = checked((int)r.ReadU32());
        return new ChatOperation(r.ReadBytes(length));
    }

    /// <summary>Handle saved chapter (mgz/fast/__init__.py:287-292).</summary>
    internal static SaveOperation Save(ByteReader r)
    {
        r.Skip(-4);
        var pos = r.Pos;
        var length = checked((int)r.ReadU32());
        r.Skip(4);
        r.Skip(length - pos - 8);
        return new SaveOperation();
    }

    /// <summary>Handle actions (mgz/fast/__init__.py:251-267).</summary>
    internal static ActionOperation Action(ByteReader r)
    {
        var length = checked((int)r.ReadU32());
        int actionId = r.ReadU8(); // unsigned, like int.from_bytes(..., 'little')
        var actionBytes = r.ReadBytes(length - 1);
        var sequence = r.ReadU32();
        var actionType = Enum.IsDefined((ActionType)actionId) ? (ActionType)actionId : ActionType.Error;
        ActionData payload;
        if (actionType == ActionType.Postgame)
        {
            var rest = r.ReadBytes(r.Remaining);
            var all = new byte[actionBytes.Length + rest.Length];
            actionBytes.CopyTo(all, 0);
            rest.CopyTo(all, actionBytes.Length);
            payload = new ActionData { Bytes = all };
        }
        else
        {
            try
            {
                payload = ActionParsers.ParseAction(actionType, actionBytes);
            }
            catch (MgzParseException)
            {
                return new ActionOperation(ActionType.Error, new ActionData());
            }
            catch (IndexOutOfRangeException)
            {
                return new ActionOperation(ActionType.Error, new ActionData());
            }
            catch (ArgumentOutOfRangeException)
            {
                return new ActionOperation(ActionType.Error, new ActionData());
            }
        }
        payload.Sequence = sequence;
        return new ActionOperation(actionType, payload);
    }

    /// <summary>Handle DE postgame (mgz/fast/__init__.py:295-328). Big-endian over a reversed buffer.</summary>
    internal static PostgameOperation Postgame(ByteReader r)
    {
        var raw = r.ReadBytes(r.Remaining);
        Array.Reverse(raw);
        var rev = new ByteReader(raw);
        rev.Skip(8);
        ReadU32Be(rev); // version
        var numBlocks = ReadU32Be(rev);
        uint? worldTime = null;
        var leaderboards = new List<Leaderboard>();
        for (var i = 0; i < numBlocks; i++)
        {
            var identifier = ReadU32Be(rev);
            var length = checked((int)ReadU32Be(rev));
            var blockBytes = rev.ReadBytes(length);
            Array.Reverse(blockBytes);
            var block = new ByteReader(blockBytes);
            switch ((PostgameBlock)identifier)
            {
                case PostgameBlock.WorldTime:
                    worldTime = block.ReadU32();
                    break;
                case PostgameBlock.Leaderboards:
                    var numLeaderboards = block.ReadU32();
                    for (var lb = 0; lb < numLeaderboards; lb++)
                    {
                        var leaderboardId = block.ReadU32();
                        block.ReadU16();
                        var numPlayers = block.ReadU32();
                        var players = new List<LeaderboardPlayer>();
                        for (var p = 0; p < numPlayers; p++)
                        {
                            var number = block.ReadI32();
                            var rank = block.ReadI32();
                            var rating = block.ReadI32();
                            players.Add(new LeaderboardPlayer(number, rank, rating));
                        }
                        leaderboards.Add(new Leaderboard(leaderboardId, players));
                    }
                    break;
                default:
                    throw new MgzParseException("unparsed postgame block", rev.Pos);
            }
        }
        return new PostgameOperation(worldTime, leaderboards);
    }

    private static uint ReadU32Be(ByteReader r)
        => BinaryPrimitives.ReadUInt32BigEndian(r.ReadBytes(4));
}

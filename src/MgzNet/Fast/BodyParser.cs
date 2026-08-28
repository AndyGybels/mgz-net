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
        using var buffer = new MemoryStream();
        input.CopyTo(buffer);
        var r = new ByteReader(buffer.ToArray());
        Meta(r);
        while (true)
        {
            (Operation, BodyOperation?) result;
            try
            {
                if (r.Remaining < 4)
                    break;
                result = ParseOperation(r);
            }
            catch (MgzParseException)
            {
                // Mirrors struct.error -> EOFError ending the Python loop.
                break;
            }
            yield return result;
        }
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

    /// <summary>Handle a body operation (mgz/fast/__init__.py:347-367).</summary>
    internal static (Operation Op, BodyOperation? Payload) ParseOperation(ByteReader r)
    {
        var opId = r.ReadU32();
        if (!Enum.IsDefined((Operation)opId))
            return (Operation.Save, Save(r));
        var opType = (Operation)opId;
        return opType switch
        {
            Operation.Action => (opType, Action(r)),
            Operation.Sync => (opType, Sync(r)),
            Operation.Viewlock => (opType, Viewlock(r)),
            Operation.Chat => (opType, Chat(r)),
            Operation.Postgame => (opType, Postgame(r)),
            _ => throw new MgzParseException("unknown data received", r.Pos),
        };
    }

    /// <summary>Handle synchronizations (mgz/fast/__init__.py:14-69).</summary>
    internal static SyncOperation Sync(ByteReader r)
    {
        var increment = r.ReadU32();
        var marker = r.ReadU32();
        if (marker != 0)
        {
            r.Skip(-4);
            return new SyncOperation(increment, null, null, new Dictionary<uint, SyncPlayerStats>());
        }
        // '<4xI4xI'
        r.Skip(4);
        var checksum = r.ReadU32();
        r.Skip(4);
        var isDe = r.ReadU32();
        if (isDe == 0)
        {
            r.Skip(8);
            return new SyncOperation(increment, checksum, null, new Dictionary<uint, SyncPlayerStats>());
        }
        r.Skip(-16);
        var values = new uint[MaxPlayers * SyncLenPerPlayer];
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
        return new ActionOperation(actionType, payload with { Sequence = sequence });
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

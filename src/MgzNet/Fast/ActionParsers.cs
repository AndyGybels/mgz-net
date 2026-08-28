using System.Buffers.Binary;

namespace MgzNet.Fast;

/// <summary>
/// Action payload parsers (mirrors parse_action in mgz/fast/__init__.py:78-248
/// and parse_action_71094 in mgz/fast/actions.py).
/// </summary>
internal static class ActionParsers
{
    // Indexed reads mirroring struct.unpack_from; out-of-range access throws
    // (caught by BodyParser.Action and turned into ActionType.Error).
    private static sbyte I8(byte[] d, int off) => unchecked((sbyte)d[off]);
    private static short I16(byte[] d, int off) => BinaryPrimitives.ReadInt16LittleEndian(Slice(d, off, 2));
    private static int I32(byte[] d, int off) => BinaryPrimitives.ReadInt32LittleEndian(Slice(d, off, 4));
    private static uint U32(byte[] d, int off) => BinaryPrimitives.ReadUInt32LittleEndian(Slice(d, off, 4));
    private static float F32(byte[] d, int off) => BinaryPrimitives.ReadSingleLittleEndian(Slice(d, off, 4));

    private static ReadOnlySpan<byte> Slice(byte[] d, int off, int len)
    {
        if (off < 0 || off + len > d.Length)
            throw new MgzParseException($"action read at {off} past end ({d.Length})", off);
        return d.AsSpan(off, len);
    }

    private static List<uint> ReadIds(byte[] d, int off, int count)
    {
        var ids = new List<uint>(count);
        for (var i = 0; i < count; i++)
            ids.Add(U32(d, off + i * 4));
        return ids;
    }

    private static bool FlagsAt(byte[] d, int off) => Flags.CheckFlags(Slice(d, off, 4));

    /// <summary>Parse player, objects, and coordinates from actions (mgz/fast/__init__.py:78-248).</summary>
    public static ActionData ParseAction(ActionType type, byte[] d)
    {
        var playerId = I8(d, 0);
        var length = I16(d, 1);
        if (d.Length == length + 3)
            return ParseAction71094(type, playerId, d[3..]);

        switch (type)
        {
            case ActionType.Resign:
                return new ActionData { PlayerId = d[0] };
            case ActionType.Tribute:
                return new ActionData
                {
                    PlayerId = I8(d, 0),
                    PlayerIdTo = I8(d, 1),
                    ResourceId = I8(d, 2),
                    Amount = F32(d, 3),
                    Fee = F32(d, 7),
                };
            case ActionType.DeTribute:
                return new ActionData
                {
                    PlayerId = I8(d, 0),
                    PlayerIdTo = I8(d, 1),
                    Wood = F32(d, 7),
                    Food = F32(d, 11),
                    Gold = F32(d, 15),
                    Stone = F32(d, 19),
                };
            case ActionType.Move:
            {
                // '<b6xI2f'
                var selected = U32(d, 7);
                var x = F32(d, 11);
                var y = F32(d, 15);
                var ids = new List<uint>();
                if (selected != 255)
                {
                    var offset = FlagsAt(d, 19) ? 4 : 0;
                    ids = ReadIds(d, 19 + offset, checked((int)selected));
                }
                return new ActionData { PlayerId = I8(d, 0), X = x, Y = y, ObjectIds = ids };
            }
            case ActionType.Create:
                // '<3xhx2f'
                return new ActionData { PlayerId = I16(d, 3), X = F32(d, 6), Y = F32(d, 10) };
            case ActionType.Order:
            {
                // '<b2xIh2x2f'
                var targetId = U32(d, 3);
                var selected = I16(d, 7);
                var x = F32(d, 11);
                var y = F32(d, 15);
                var ids = new List<uint>();
                if (selected != 255)
                {
                    var offset = FlagsAt(d, 19) ? 4 : 0;
                    ids = ReadIds(d, 19 + offset, selected);
                }
                return new ActionData { PlayerId = I8(d, 0), TargetId = targetId, X = x, Y = y, ObjectIds = ids };
            }
            case ActionType.Build:
                // '<xh2fI'
                return new ActionData
                {
                    PlayerId = I16(d, 1),
                    X = F32(d, 3),
                    Y = F32(d, 7),
                    BuildingId = U32(d, 11),
                };
            case ActionType.Stance:
                // '<xb{n}I'
                return new ActionData { StanceId = I8(d, 1), ObjectIds = ReadIds(d, 2, d[0]) };
            case ActionType.Research:
            {
                // '<3xIh'
                var objectId = U32(d, 3);
                var pid = I16(d, 7);
                int technologyId = d.Length >= 19 ? checked((int)U32(d, 11)) : I16(d, 9);
                return new ActionData { PlayerId = pid, TechnologyId = technologyId, ObjectIds = [objectId] };
            }
            case ActionType.Formation:
                // '<xhI{n}I'
                return new ActionData
                {
                    PlayerId = I16(d, 1),
                    FormationId = checked((int)U32(d, 3)),
                    ObjectIds = ReadIds(d, 7, d[0]),
                };
            case ActionType.Queue:
                // '<3xIhh'
                return new ActionData
                {
                    ObjectIds = [U32(d, 3)],
                    UnitId = I16(d, 7),
                    Amount = I16(d, 9),
                };
            case ActionType.GatherPoint:
                // '<3xi4x2f{n}I'
                return new ActionData
                {
                    TargetId = I32(d, 3),
                    X = F32(d, 11),
                    Y = F32(d, 15),
                    ObjectIds = ReadIds(d, 19, d[0]),
                };
            case ActionType.Multiqueue:
                // '<3xhxb{n}I' (count byte at offset 5)
                return new ActionData
                {
                    UnitId = I16(d, 3),
                    Amount = I8(d, 6),
                    ObjectIds = ReadIds(d, 7, d[5]),
                };
            case ActionType.Patrol:
                // '<3xf36xf36x{n}I'
                return new ActionData
                {
                    X = F32(d, 3),
                    Y = F32(d, 43),
                    ObjectIds = ReadIds(d, 83, d[0]),
                };
            case ActionType.Special:
            {
                // '<3xib3x2f4x4b'
                var targetId = I32(d, 3);
                var orderId = I8(d, 7);
                var x = F32(d, 11);
                var y = F32(d, 15);
                var offset = FlagsAt(d, 23) ? 4 : 0;
                var ids = ReadIds(d, 23 + offset, d[0]);
                var data = new ActionData { ObjectIds = ids, OrderId = orderId };
                if (x > 0 && y > 0)
                    data = data with { X = x, Y = y };
                if (targetId > 0)
                    data = data with { TargetId = targetId };
                return data;
            }
            case ActionType.BackToWork:
                return new ActionData { ObjectIds = [U32(d, 3)] };
            case ActionType.Ungarrison:
            {
                // '<h', then '<3x2f8x{selected}I'
                var selected = I16(d, 0);
                var x = F32(d, 3);
                var y = F32(d, 7);
                var ids = ReadIds(d, 19, selected);
                return x > 0 && y > 0
                    ? new ActionData { ObjectIds = ids, X = x, Y = y }
                    : new ActionData { ObjectIds = ids };
            }
            case ActionType.Buy:
            case ActionType.Sell:
                return new ActionData { PlayerId = I8(d, 0), ResourceId = I8(d, 1), Amount = I8(d, 2) };
            case ActionType.Delete:
                // '<3x2I'
                return new ActionData { PlayerId = checked((int)U32(d, 7)), ObjectIds = [U32(d, 3)] };
            case ActionType.TownBell:
                return new ActionData { ObjectIds = [U32(d, 3)] };
            case ActionType.Wall:
            {
                var selectionCount = d[0];
                var idsOffset = d.Length - selectionCount * 4;
                int pid, xStart, yStart, xEnd, yEnd;
                uint buildingId;
                if (idsOffset > 15)
                {
                    // DE: coordinates are zero-prefixed ('<bxbxbxbxbx2h1i', offset=1)
                    pid = I8(d, 1);
                    xStart = I8(d, 3);
                    yStart = I8(d, 5);
                    xEnd = I8(d, 7);
                    yEnd = I8(d, 9);
                    buildingId = (ushort)I16(d, 11);
                }
                else
                {
                    // '<5bx2h1i', offset=1
                    pid = I8(d, 1);
                    xStart = I8(d, 2);
                    yStart = I8(d, 3);
                    xEnd = I8(d, 4);
                    yEnd = I8(d, 5);
                    buildingId = (ushort)I16(d, 7);
                }
                return new ActionData
                {
                    PlayerId = pid,
                    X = xStart,
                    Y = yStart,
                    XEnd = xEnd,
                    YEnd = yEnd,
                    BuildingId = buildingId,
                    ObjectIds = ReadIds(d, idsOffset, selectionCount),
                };
            }
            case ActionType.Game:
                return new ActionData { PlayerId = d[1], CommandId = d[0] };
            case ActionType.Flare:
                // '<19x2fb'
                return new ActionData { PlayerId = I8(d, 27), X = F32(d, 19), Y = F32(d, 23) };
            case ActionType.Repair:
            {
                // '<3xI4b'
                var targetId = U32(d, 3);
                var offset = FlagsAt(d, 7) ? 4 : 0;
                return new ActionData { TargetId = targetId, ObjectIds = ReadIds(d, 7 + offset, d[0]) };
            }
            case ActionType.Stop:
                // '<x{n}I'
                return new ActionData { ObjectIds = ReadIds(d, 1, d[0]) };
            case ActionType.Gate:
                return new ActionData { ObjectIds = [U32(d, 3)] };
            case ActionType.Follow:
                // '<7x{n}I'
                return new ActionData { ObjectIds = ReadIds(d, 7, d[0]) };
            case ActionType.Guard:
            {
                // struct.unpack (exact length required)
                if (d.Length != 7 + d[0] * 4)
                    throw new MgzParseException("guard length mismatch", 0);
                return new ActionData { ObjectIds = ReadIds(d, 7, d[0]) };
            }
            case ActionType.AttackGround:
            {
                // '<b2x2f4b'
                var selected = I8(d, 0);
                var x = F32(d, 3);
                var y = F32(d, 7);
                var offset = FlagsAt(d, 11) ? 4 : 0;
                var ids = selected > 0 ? ReadIds(d, 11 + offset, selected) : new List<uint>();
                return new ActionData { ObjectIds = ids, X = x, Y = y };
            }
            case ActionType.AddWaypoint:
            {
                // '<xb2b'
                var selected = I8(d, 1);
                var x = I8(d, 2);
                var y = I8(d, 3);
                var ids = selected > 0 ? ReadIds(d, 4, selected) : new List<uint>();
                return new ActionData { ObjectIds = ids, X = x, Y = y };
            }
            case ActionType.DeQueue:
                // '<b4xhbx{n}I' (count byte at offset 3)
                return new ActionData
                {
                    PlayerId = I8(d, 0),
                    UnitId = I16(d, 5),
                    Amount = I8(d, 7),
                    ObjectIds = ReadIds(d, 9, d[3]),
                };
            case ActionType.DeAttackMove:
                // '<3xf36xf36x{n}I'
                return new ActionData
                {
                    X = F32(d, 3),
                    Y = F32(d, 43),
                    ObjectIds = ReadIds(d, 83, d[0]),
                };
            case ActionType.DeAutoscout:
                // '<x{n}I'
                return new ActionData { ObjectIds = ReadIds(d, 1, d[0]) };
            default:
                return new ActionData();
        }
    }

    /// <summary>Action parsing for DE >= build 71094 (mgz/fast/actions.py).</summary>
    public static ActionData ParseAction71094(ActionType type, int playerId, byte[] raw)
    {
        var r = new ByteReader(raw);
        var payload = new ActionData();
        switch (type)
        {
            case ActionType.Resign:
                r.ReadI8();
                break;
            case ActionType.Research:
            {
                // '<Ihh5x'
                var objectId = r.ReadU32();
                var selected = r.ReadI16();
                var technologyId = r.ReadI16();
                r.Skip(5);
                for (var i = 0; i < selected; i++)
                    r.ReadU32(); // selected building ids (unused upstream)
                payload = new ActionData { TechnologyId = technologyId, ObjectIds = [objectId] };
                break;
            }
            case ActionType.Game:
            {
                var commandId = r.ReadI16();
                payload = new ActionData { CommandId = commandId };
                if (commandId == 0)
                {
                    // '<2xhhfb'
                    r.Skip(2);
                    r.ReadI16(); // source player
                    var targetPlayer = r.ReadI16();
                    r.ReadF32(); // mode float
                    var mode = r.ReadI8();
                    payload = payload with { PlayerIdTo = targetPlayer, DiplomacyMode = mode };
                }
                else if (commandId == 1)
                {
                    r.Skip(6);
                    payload = payload with { Speed = r.ReadF32() };
                }
                else if (commandId is 13 or 14 or 17 or 18)
                {
                    r.Skip(4);
                    payload = payload with { Number = r.ReadI16() };
                }
                break;
            }
            case ActionType.DeQueue:
            {
                // '<h4xhhh'
                var selected = r.ReadI16();
                r.Skip(4);
                r.ReadI16(); // building type
                var unitId = r.ReadI16();
                var amount = r.ReadI16();
                var ids = ReadIdList(r, selected);
                payload = new ActionData { ObjectIds = ids, Amount = amount, UnitId = unitId };
                break;
            }
            case ActionType.Move:
            {
                // '<4x2fh'
                r.Skip(4);
                var x = r.ReadF32();
                var y = r.ReadF32();
                var selected = r.ReadI16();
                r.Skip(4);
                var ids = selected > 0 ? ReadIdList(r, selected) : new List<uint>();
                payload = new ActionData { ObjectIds = ids, X = x, Y = y };
                break;
            }
            case ActionType.Order:
            {
                // '<I2fh'
                var targetId = r.ReadU32();
                var x = r.ReadF32();
                var y = r.ReadF32();
                var selected = r.ReadI16();
                r.Skip(4);
                var ids = selected > 0 ? ReadIdList(r, selected) : new List<uint>();
                payload = new ActionData { ObjectIds = ids, TargetId = targetId, X = x, Y = y };
                break;
            }
            case ActionType.Build:
            {
                // '<h2xffI8xhbb'
                var selected = r.ReadI16();
                r.Skip(2);
                var x = r.ReadF32();
                var y = r.ReadF32();
                var buildingId = r.ReadU32();
                r.Skip(8);
                r.ReadI16();
                r.ReadI8();
                r.ReadI8();
                var ids = ReadIdList(r, selected);
                payload = new ActionData { BuildingId = buildingId, ObjectIds = ids, X = x, Y = y };
                break;
            }
            case ActionType.GatherPoint:
            {
                // '<h2xffii'
                var selected = r.ReadI16();
                r.Skip(2);
                var x = r.ReadF32();
                var y = r.ReadF32();
                var targetId = r.ReadI32();
                var targetType = r.ReadI32();
                var ids = ReadIdList(r, selected);
                payload = new ActionData { TargetId = targetId, TargetType = targetType, X = x, Y = y, ObjectIds = ids };
                break;
            }
            case ActionType.DeMultiGatherpoint:
            {
                // Best guess upstream; other unknown data in the payload.
                var targetId = r.ReadI32();
                var x = r.ReadF32();
                var y = r.ReadF32();
                payload = new ActionData { TargetId = targetId, X = x, Y = y };
                break;
            }
            case ActionType.Stance:
            {
                var selected = r.ReadU32();
                var stanceId = r.ReadU32();
                var ids = ReadIdList(r, checked((int)selected));
                payload = new ActionData { StanceId = checked((int)stanceId), ObjectIds = ids };
                break;
            }
            case ActionType.Special:
            {
                // '<Iiff4xh2xh2x'
                var selected = r.ReadU32();
                var targetId = r.ReadI32();
                var x = r.ReadF32();
                var y = r.ReadF32();
                r.Skip(4);
                var slotId = r.ReadI16();
                r.Skip(2);
                var orderId = r.ReadI16();
                r.Skip(2);
                var ids = ReadIdList(r, checked((int)selected));
                payload = new ActionData
                {
                    OrderId = orderId, SlotId = slotId, TargetId = targetId, X = x, Y = y, ObjectIds = ids,
                };
                break;
            }
            case ActionType.Formation:
            {
                var selected = r.ReadU32();
                var formationId = r.ReadU32();
                var ids = ReadIdList(r, checked((int)selected));
                payload = new ActionData { FormationId = checked((int)formationId), ObjectIds = ids };
                break;
            }
            case ActionType.Buy:
            case ActionType.Sell:
            {
                var resourceId = r.ReadI16();
                var amount = r.ReadI16();
                var objectId = r.ReadU32();
                payload = new ActionData { ResourceId = resourceId, Amount = amount, ObjectIds = [objectId] };
                break;
            }
            case ActionType.DeTransform:
            {
                var objectId = r.ReadU32();
                r.ReadU32();
                payload = new ActionData { ObjectIds = [objectId] };
                break;
            }
            case ActionType.AiOrder:
            {
                // '<II4xIff' (used for autoscout moves)
                r.ReadU32();
                var objectId = r.ReadU32();
                r.Skip(4);
                r.ReadU32();
                var x = r.ReadF32();
                var y = r.ReadF32();
                payload = new ActionData { ObjectIds = [objectId], X = x, Y = y };
                break;
            }
            case ActionType.BackToWork:
            case ActionType.Delete:
                payload = new ActionData { ObjectIds = [r.ReadU32()] };
                break;
            case ActionType.Wall:
            {
                // '<IHHHHI'
                var selected = r.ReadU32();
                var x1 = r.ReadU16();
                var y1 = r.ReadU16();
                var x2 = r.ReadU16();
                var y2 = r.ReadU16();
                var buildingId = r.ReadU32();
                r.Skip(8);
                var ids = ReadIdList(r, checked((int)selected));
                payload = new ActionData
                {
                    ObjectIds = ids, X = x1, Y = y1, XEnd = x2, YEnd = y2, BuildingId = buildingId,
                };
                break;
            }
            case ActionType.Patrol:
            case ActionType.DeAttackMove:
            {
                // '<I4xf36xf36x'
                var selected = r.ReadU32();
                r.Skip(4);
                var x = r.ReadF32();
                r.Skip(36);
                var y = r.ReadF32();
                r.Skip(36);
                var ids = ReadIdList(r, checked((int)selected));
                payload = new ActionData { ObjectIds = ids, X = x, Y = y };
                break;
            }
            case ActionType.Ungarrison:
            {
                // '<IffiI'
                var selected = r.ReadU32();
                var x = r.ReadF32();
                var y = r.ReadF32();
                var targetId = r.ReadI32();
                r.ReadU32();
                var ids = ReadIdList(r, checked((int)selected));
                payload = new ActionData { ObjectIds = ids, X = x, Y = y, TargetId = targetId };
                break;
            }
            case ActionType.Flare:
            {
                // '<4xffb'
                r.Skip(4);
                var x = r.ReadF32();
                var y = r.ReadF32();
                var num = r.ReadI8();
                var targets = new List<int>(num);
                for (var i = 0; i < num; i++)
                    targets.Add(r.ReadI8());
                payload = new ActionData { X = x, Y = y, Targets = targets };
                break;
            }
            case ActionType.TownBell:
            {
                var buildingId = r.ReadU32();
                var mode = r.ReadI8();
                payload = new ActionData { BuildingId = buildingId, Mode = mode };
                break;
            }
            case ActionType.Stop:
            {
                var selected = r.ReadU32();
                payload = new ActionData { ObjectIds = ReadIdList(r, checked((int)selected)) };
                break;
            }
            case ActionType.Follow:
            case ActionType.Guard:
            {
                var selected = r.ReadU32();
                var targetId = r.ReadU32();
                payload = new ActionData { ObjectIds = ReadIdList(r, checked((int)selected)), TargetId = targetId };
                break;
            }
            case ActionType.AttackGround:
            {
                var selected = r.ReadU32();
                var x = r.ReadF32();
                var y = r.ReadF32();
                r.Skip(4);
                payload = new ActionData { ObjectIds = ReadIdList(r, checked((int)selected)), X = x, Y = y };
                break;
            }
            case ActionType.Repair:
            {
                var selected = r.ReadU32();
                var targetId = r.ReadU32();
                r.Skip(4);
                payload = new ActionData { ObjectIds = ReadIdList(r, checked((int)selected)), TargetId = targetId };
                break;
            }
            case ActionType.DeTribute:
            {
                var wood = r.ReadF32();
                var food = r.ReadF32();
                var gold = r.ReadF32();
                var stone = r.ReadF32();
                r.Skip(16); // cost[4]
                r.Skip(8); // attribute id[4]
                var targetId = r.ReadU8();
                payload = new ActionData
                {
                    PlayerIdTo = targetId, Food = food, Wood = wood, Stone = stone, Gold = gold,
                };
                break;
            }
            case ActionType.Gate:
            case ActionType.DropRelic:
                payload = new ActionData { ObjectIds = [r.ReadU32()] };
                break;
            case ActionType.DeAutoscout:
            case ActionType.RathaAbility:
            {
                var selected = r.ReadU32();
                payload = new ActionData { ObjectIds = ReadIdList(r, checked((int)selected)) };
                break;
            }
            case ActionType.Make:
            {
                // '<H6xh'
                var buildingId = r.ReadU16();
                r.Skip(6);
                var unitId = r.ReadI16();
                payload = new ActionData { BuildingId = buildingId, UnitId = unitId };
                break;
            }
        }
        return payload with { PlayerId = playerId };
    }

    private static List<uint> ReadIdList(ByteReader r, int count)
    {
        var ids = new List<uint>(count);
        for (var i = 0; i < count; i++)
            ids.Add(r.ReadU32());
        return ids;
    }
}

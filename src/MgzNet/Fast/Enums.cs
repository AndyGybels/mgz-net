namespace MgzNet.Fast;

/// <summary>Body operation types (mirrors mgz/fast/enums.py Operation).</summary>
public enum Operation
{
    Action = 1,
    Sync = 2,
    Viewlock = 3,
    Chat = 4,
    Start = 5,
    Postgame = 6,
    Save = 7,
}

/// <summary>Action types (mirrors mgz/fast/enums.py Action).</summary>
/// <remarks>
/// Members keep upstream mgz names. Where upstream marked an id unknown, the
/// real game-internal command name (recovered from the game's command
/// registration table) is documented on the member. Notably there is no
/// unqueue command: cancelling production is a QUEUE/MULTI_QUEUE action with
/// a negative amount.
/// </remarks>
public enum ActionType
{
    Error = -1,
    Order = 0,
    Stop = 1,
    Work = 2,
    Move = 3,
    Create = 4,
    AddAttribute = 5,
    GiveAttribute = 6,
    AiOrder = 10,
    Resign = 11,
    Spectate = 15,
    AddWaypoint = 16,
    Stance = 18,
    Guard = 19,
    Follow = 20,
    Patrol = 21,
    Formation = 23,
    Save = 27,
    GroupMultiWaypoints = 31,
    Chapter = 32,
    DeAttackMove = 33,
    /// <summary>Game-internal name: ATTACK_MOVE_TARGET.</summary>
    HdUnknown34 = 34,
    DeRetreat = 35,
    /// <summary>Game-internal name: UNIT_TYPE_AI_STATE (set stance for all units of a type).</summary>
    DeUnknown37 = 37,
    DeAutoscout = 38,
    /// <summary>Game-internal name: STOP_ALL.</summary>
    DeUnknown39 = 39,
    DeUnknown40 = 40,
    DeTransform = 41,
    /// <summary>Game-internal name: TRANSFORM_OBJECTS (multi-unit transform; Ratha melee/ranged toggle is one use).</summary>
    RathaAbility = 43,
    /// <summary>Game-internal name: SEEK_SHELTER (garrison units into nearest buildings).</summary>
    De107A = 44,
    /// <summary>Game-internal name: BUILDING_COMMAND_QUEUE (queued commands on buildings).</summary>
    DeMultiGatherpoint = 45,
    AiCommand = 53,
    DeUnknown80 = 80,
    Make = 100,
    Research = 101,
    Build = 102,
    Game = 103,
    Wall = 105,
    Delete = 106,
    AttackGround = 107,
    Tribute = 108,
    /// <summary>Game-internal name: TRADE_ATTRIBUTE.</summary>
    DeUnknown109 = 109,
    Repair = 110,
    Ungarrison = 111,
    Multiqueue = 112,
    Gate = 114,
    Flare = 115,
    Special = 117,
    Queue = 119,
    GatherPoint = 120,
    Sell = 122,
    Buy = 123,
    DropRelic = 126,
    TownBell = 127,
    BackToWork = 128,
    DeQueue = 129,
    /// <summary>Game-internal name: SET_GATHER_STATE.</summary>
    DeUnknown130 = 130,
    /// <summary>Game-internal name: DELETE_OBJECTS (mass delete).</summary>
    DeUnknown131 = 131,
    /// <summary>Game-internal name: GO_BACK_TO_WORK2.</summary>
    DeUnknown134 = 134,
    /// <summary>Game-internal name: CHANGE_PLAYER_NAME.</summary>
    DeUnknown135 = 135,
    /// <summary>Game-internal name: SEND_AI_SIGNAL.</summary>
    DeUnknown136 = 136,
    /// <summary>Game-internal name: AI_EFFECT_AMOUNT.</summary>
    DeUnknown137 = 137,
    /// <summary>Game-internal name: AI_EFFECT_PERCENT.</summary>
    DeUnknown138 = 138,
    /// <summary>Game-internal name: ALL_BACK_TO_WORK.</summary>
    De107B = 140,
    /// <summary>Game-internal name: GIVE_ATTRIBUTES (multi-resource tribute).</summary>
    DeTribute = 196,
    Postgame = 255,
}

/// <summary>Postgame block types (mirrors mgz/fast/enums.py Postgame).</summary>
public enum PostgameBlock
{
    WorldTime = 1,
    Leaderboards = 2,
}

/// <summary>Age types (mirrors mgz/fast/enums.py Age).</summary>
public enum Age
{
    DarkAge = 1,
    FeudalAge = 2,
    CastleAge = 3,
    ImperialAge = 4,
}

/// <summary>Maps C# enum names back to upstream Python names (e.g. DeQueue → DE_QUEUE).</summary>
public static class ActionTypeNames
{
    public static string ToPython(ActionType t) => t switch
    {
        ActionType.HdUnknown34 => "HD_UNKNOWN_34",
        ActionType.DeUnknown37 => "DE_UNKNOWN_37",
        ActionType.DeUnknown39 => "DE_UNKNOWN_39",
        ActionType.DeUnknown40 => "DE_UNKNOWN_40",
        ActionType.De107A => "DE_107_A",
        ActionType.De107B => "DE_107_B",
        ActionType.DeUnknown80 => "DE_UNKNOWN_80",
        ActionType.DeUnknown109 => "DE_UNKNOWN_109",
        ActionType.DeUnknown130 => "DE_UNKNOWN_130",
        ActionType.DeUnknown131 => "DE_UNKNOWN_131",
        ActionType.DeUnknown134 => "DE_UNKNOWN_134",
        ActionType.DeUnknown135 => "DE_UNKNOWN_135",
        ActionType.DeUnknown136 => "DE_UNKNOWN_136",
        ActionType.DeUnknown137 => "DE_UNKNOWN_137",
        ActionType.DeUnknown138 => "DE_UNKNOWN_138",
        _ => ToSnakeUpper(t.ToString()),
    };

    private static string ToSnakeUpper(string pascal)
    {
        var sb = new System.Text.StringBuilder();
        for (var i = 0; i < pascal.Length; i++)
        {
            if (i > 0 && char.IsUpper(pascal[i]))
                sb.Append('_');
            sb.Append(char.ToUpperInvariant(pascal[i]));
        }
        return sb.ToString();
    }
}

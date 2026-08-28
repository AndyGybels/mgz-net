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
    HdUnknown34 = 34,
    DeRetreat = 35,
    DeUnknown37 = 37,
    DeAutoscout = 38,
    DeUnknown39 = 39,
    DeUnknown40 = 40,
    DeTransform = 41,
    RathaAbility = 43,
    De107A = 44,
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
    DeUnknown130 = 130,
    DeUnknown131 = 131,
    DeUnknown134 = 134,
    DeUnknown135 = 135,
    DeUnknown136 = 136,
    DeUnknown137 = 137,
    DeUnknown138 = 138,
    De107B = 140,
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

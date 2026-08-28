namespace MgzNet;

/// <summary>Version detection (mirrors mgz/util.py get_version/get_save_version).</summary>
public static class VersionDetector
{
    public static double GetSaveVersion(double oldVersion, int newVersion)
    {
        if (oldVersion == -1)
        {
            if (newVersion == 37)
                return 37.0;
            return Math.Round(newVersion / (double)(1 << 16), 2);
        }
        return oldVersion;
    }

    public static GameVersion GetVersion(string gameVersion, double saveVersion, int? logVersion)
    {
        if (gameVersion == "VER 9.3")
            return GameVersion.Aok;
        if (gameVersion == "VER 9.4")
        {
            if (logVersion == 3)
                return GameVersion.Aoc10;
            if (logVersion == 5 || saveVersion >= 12.97)
                return GameVersion.DE;
            if (saveVersion >= 12.36)
                return GameVersion.HD;
            if (logVersion == 4)
                return GameVersion.Aoc10c;
            return GameVersion.Aoc;
        }
        if (gameVersion == "VER 9.8")
            return GameVersion.UserPatch12;
        if (gameVersion == "VER 9.9")
            return GameVersion.UserPatch13;
        if (gameVersion == "VER 9.A")
            return GameVersion.UserPatch14Rc2;
        if (gameVersion is "VER 9.B" or "VER 9.C" or "VER 9.D")
            return GameVersion.UserPatch14;
        if (gameVersion is "VER 9.E" or "VER 9.F")
            return GameVersion.UserPatch15;
        if (gameVersion == "MCP 9.F")
            return GameVersion.Mcp;
        throw new MgzParseException(
            $"unsupported version: {gameVersion}, {saveVersion}, {logVersion}", 0);
    }
}

/// <summary>Flag-byte helpers (mirrors mgz/util.py check_flags).</summary>
public static class Flags
{
    public static bool CheckFlags(ReadOnlySpan<byte> peek)
    {
        foreach (var b in peek)
        {
            if (b is not (0 or 1))
                return false;
        }
        return true;
    }
}

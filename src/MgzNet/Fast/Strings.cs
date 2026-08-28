namespace MgzNet.Fast;

/// <summary>String readers for the various header formats (mirrors mgz/fast/header.py).</summary>
public static class Strings
{
    /// <summary>AOC string: i16 length + bytes.</summary>
    public static byte[] AocString(ByteReader r)
    {
        var length = r.ReadI16();
        return r.ReadBytes(length);
    }

    /// <summary>Length-prefixed (4 byte) string.</summary>
    public static byte[] IntPrefixedString(ByteReader r)
    {
        var length = r.ReadU32();
        return r.ReadBytes(checked((int)length));
    }

    /// <summary>DE string: magic 60 0A, then i16 length + bytes.</summary>
    public static byte[] DeString(ByteReader r)
    {
        var pos = r.Pos;
        var magic = r.ReadBytes(2);
        if (magic[0] != 0x60 || magic[1] != 0x0A)
            throw new MgzParseException(
                $"de_string magic mismatch at pos {pos}: expected 60 0a, got {Convert.ToHexStringLower(magic)}", pos);
        var length = r.ReadI16();
        return r.ReadBytes(length);
    }

    /// <summary>HD string: i16 length, then magic 60 0A, then bytes.</summary>
    public static byte[] HdString(ByteReader r)
    {
        var length = r.ReadI16();
        var pos = r.Pos;
        var magic = r.ReadBytes(2);
        if (magic[0] != 0x60 || magic[1] != 0x0A)
            throw new MgzParseException(
                $"hd_string magic mismatch at pos {pos}: expected 60 0a, got {Convert.ToHexStringLower(magic)}", pos);
        return r.ReadBytes(length);
    }
}

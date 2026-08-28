using System.Buffers.Binary;

namespace MgzNet.Fast;

/// <summary>
/// Byte-level object scanning (mirrors the compiled regexes and object_block
/// machinery of mgz/fast/header.py:28-119, without regex).
/// </summary>
internal static class ObjectSearch
{
    // Object class ids that start an object record.
    private static ReadOnlySpan<byte> Classes => [0x0A, 0x1E, 0x46, 0x50, 0x14];

    private static ReadOnlySpan<byte> BlockEnd => [0x00, 0x0B];

    // 647: junk DE object, thousands per file (SKIP_OBJECTS fingerprint).
    private static ReadOnlySpan<byte> SkipObjectFingerprint => [0x1E, 0x00, 0x87, 0x02];

    /// <summary>
    /// Find the object-start pattern for a player:
    /// (0A|1E|46|50|14) playerNumber (?!FFFF)(?!0000) .{4} FFFFFFFF [^FF].
    /// Returns the absolute match index or -1. The 11-byte match must end
    /// before <paramref name="end"/>.
    /// </summary>
    public static int FindObjectStart(byte[] data, int start, int end, int playerNumber)
        => FindObjectStart(data, data.Length, start, end, playerNumber);

    /// <summary>As above, but never scanning past <paramref name="length"/> (logical buffer end).</summary>
    public static int FindObjectStart(byte[] data, int length, int start, int end, int playerNumber)
    {
        // Vectorized: anchor on the FF FF FF FF at pattern offset 6, then verify
        // the surrounding bytes. Enumerating anchor positions in ascending order
        // yields the same first match as the byte-by-byte scan.
        var limit = Math.Min(end, length) - 11; // last valid match start
        var first = Math.Max(start, 0);
        if (limit < first)
            return -1;
        ReadOnlySpan<byte> anchor = [0xFF, 0xFF, 0xFF, 0xFF];
        var search = first + 6;
        var spanEnd = limit + 10; // anchor may end at match start + 9
        while (search <= spanEnd - 3)
        {
            var rel = data.AsSpan(search, spanEnd + 1 - search).IndexOf(anchor);
            if (rel < 0)
                return -1;
            var i = search + rel - 6;
            if (i >= first &&
                Classes.IndexOf(data[i]) >= 0 &&
                data[i + 1] == unchecked((byte)playerNumber) &&
                !(data[i + 2] == 0xFF && data[i + 3] == 0xFF) &&
                !(data[i + 2] == 0x00 && data[i + 3] == 0x00) &&
                data[i + 10] != 0xFF)
            {
                return i;
            }
            search = search + rel + 1;
        }
        return -1;
    }

    /// <summary>Parse an object record ('&lt;bxH14xIxff') at an absolute offset (header.py:80-91).</summary>
    public static GameObject ParseObject(byte[] data, int offset, int index)
    {
        var classId = unchecked((sbyte)data[offset]);
        var objectId = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset + 2));
        var instanceId = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset + 18));
        var posX = BinaryPrimitives.ReadSingleLittleEndian(data.AsSpan(offset + 23));
        var posY = BinaryPrimitives.ReadSingleLittleEndian(data.AsSpan(offset + 27));
        return new GameObject(classId, objectId, instanceId, new Position(posX, posY), index);
    }

    private static int FindBlockEnd(byte[] data, int length, int from, int searchPos)
    {
        var idx = data.AsSpan(from, length - from).IndexOf(BlockEnd);
        if (idx < 0)
            throw new MgzParseException("could not find block end", searchPos);
        return from + idx;
    }

    /// <summary>
    /// Parse a block of objects starting at absolute position <paramref name="pos"/>
    /// (header.py:94-119). Returns the parsed objects and the absolute end position.
    /// Scans stop at <paramref name="length"/> (logical buffer end).
    /// </summary>
    public static (List<GameObject> Objects, int End) ObjectBlock(
        byte[] data, int length, int pos, int playerNumber, int index)
    {
        var objects = new List<GameObject>();
        int? offset = null;
        var end = 0; // relative to pos, like Python
        // Cache of the last block-end match (absolute index of the 00 0B pair).
        // Valid while pos has not advanced past it: no earlier occurrence can
        // appear, so re-searching from a smaller pos would find the same match.
        var cachedBlockEnd = -1;
        while (true)
        {
            if (offset is null or 0)
            {
                var match = FindObjectStart(data, length, pos, pos + 10000, playerNumber);
                if (cachedBlockEnd < pos)
                    cachedBlockEnd = FindBlockEnd(data, length, pos, pos);
                end = cachedBlockEnd - pos + 2;
                if (match < 0)
                    break;
                offset = match - pos;
                while (end + 8 < offset)
                {
                    cachedBlockEnd = FindBlockEnd(data, length, pos + end, pos);
                    end = cachedBlockEnd - pos + 2;
                }
            }
            if (end + 8 == offset)
                break;
            pos += offset.Value;
            // Speed optimization: skip specified fixed-length objects.
            if (!data.AsSpan(pos, 4).SequenceEqual(SkipObjectFingerprint))
                objects.Add(ParseObject(data, pos, index));
            offset = null;
            pos += 31;
        }
        return (objects, pos + end);
    }
}

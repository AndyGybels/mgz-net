using System.IO.Compression;
using System.Text;

namespace MgzNet.Fast;

/// <summary>Fast recorded-game header parser (mirrors mgz/fast/header.py).</summary>
public static partial class HeaderParser
{
    /// <summary>
    /// Read the compressed header block from the start of a recording and
    /// inflate it (raw deflate, zlib wbits=-15). Leaves <paramref name="input"/>
    /// positioned at the end of the header block (start of the body).
    /// </summary>
    internal static (ByteReader Header, uint HeaderLen) Decompress(Stream input)
    {
        Span<byte> prefix = stackalloc byte[8];
        input.ReadExactly(prefix);
        var headerLen = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(prefix);
        // prefix[4..8] is the chapter address; unused here.
        if (headerLen < 8)
            throw new MgzParseException($"invalid header length {headerLen}", 0);
        var compressed = new byte[headerLen - 8];
        input.ReadExactly(compressed);
        try
        {
            using var deflate = new DeflateStream(new MemoryStream(compressed), CompressionMode.Decompress);
            // Headers inflate at roughly 7-9x; the capacity hint avoids most growth
            // copies, and wrapping the stream's own buffer avoids the final ToArray.
            using var output = new MemoryStream(checked(compressed.Length * 9));
            deflate.CopyTo(output);
            var buffer = output.TryGetBuffer(out var segment) ? segment.Array! : output.ToArray();
            return (new ByteReader(buffer, checked((int)output.Length), 0), headerLen);
        }
        catch (InvalidDataException e)
        {
            throw new MgzParseException($"could not decompress header: {e.Message}", 8, e);
        }
    }

    /// <summary>
    /// Parse game/save/log versions. Reads the log version from the raw
    /// <paramref name="input"/> stream (first u32 after the header block) and
    /// the game/save versions from the decompressed header.
    /// </summary>
    internal static (GameVersion Version, string Game, double Save, int Log) ParseVersion(
        ByteReader header, Stream input)
    {
        Span<byte> logBytes = stackalloc byte[4];
        input.ReadExactly(logBytes);
        var log = System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(logBytes);

        var game = Encoding.ASCII.GetString(header.ReadBytes(7));
        header.Skip(1);
        double save = header.ReadF32();
        if (save == -1)
        {
            var newSave = header.ReadU32();
            save = newSave == 37 ? 37.0 : newSave / (double)(1 << 16);
        }
        save = Math.Round(save, 2);
        var version = VersionDetector.GetVersion(game, save, log);
        return (version, game, save, log);
    }
}

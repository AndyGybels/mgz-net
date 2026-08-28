using System.Buffers.Binary;

namespace MgzNet;

/// <summary>
/// Little-endian reader over an in-memory buffer, mirroring the Python
/// BytesIO + struct.unpack access pattern (relative seeks, byte searches).
/// </summary>
public sealed class ByteReader
{
    public byte[] Data { get; }
    public int Pos { get; set; }

    public ByteReader(byte[] data, int pos = 0)
        : this(data, data.Length, pos)
    {
    }

    /// <summary>
    /// Wrap a buffer whose logical content is shorter than the array
    /// (e.g. a MemoryStream's internal buffer). Bytes past
    /// <paramref name="length"/> are never read.
    /// </summary>
    public ByteReader(byte[] data, int length, int pos)
    {
        if (length < 0 || length > data.Length)
            throw new ArgumentOutOfRangeException(nameof(length));
        Data = data;
        Length = length;
        Pos = pos;
    }

    public int Length { get; }
    public int Remaining => Length - Pos;

    private ReadOnlySpan<byte> Take(int n)
    {
        if (n < 0 || Pos + n > Length)
            throw new MgzParseException($"read of {n} bytes past end of buffer (length {Length})", Pos);
        var span = Data.AsSpan(Pos, n);
        Pos += n;
        return span;
    }

    public byte ReadU8() => Take(1)[0];
    public sbyte ReadI8() => unchecked((sbyte)Take(1)[0]);
    public short ReadI16() => BinaryPrimitives.ReadInt16LittleEndian(Take(2));
    public ushort ReadU16() => BinaryPrimitives.ReadUInt16LittleEndian(Take(2));
    public int ReadI32() => BinaryPrimitives.ReadInt32LittleEndian(Take(4));
    public uint ReadU32() => BinaryPrimitives.ReadUInt32LittleEndian(Take(4));
    public long ReadI64() => BinaryPrimitives.ReadInt64LittleEndian(Take(8));
    public ulong ReadU64() => BinaryPrimitives.ReadUInt64LittleEndian(Take(8));
    public float ReadF32() => BinaryPrimitives.ReadSingleLittleEndian(Take(4));
    public double ReadF64() => BinaryPrimitives.ReadDoubleLittleEndian(Take(8));
    public byte[] ReadBytes(int n) => Take(n).ToArray();

    public void Skip(int n)
    {
        var target = Pos + n;
        if (target < 0 || target > Length)
            throw new MgzParseException($"seek to {target} outside buffer (length {Length})", Pos);
        Pos = target;
    }

    /// <summary>
    /// Find the first occurrence of <paramref name="pattern"/> at or after
    /// <paramref name="start"/> (current position when -1). Returns the absolute
    /// index or -1. Does not move <see cref="Pos"/>.
    /// </summary>
    public int Find(ReadOnlySpan<byte> pattern, int start = -1)
    {
        var from = start < 0 ? Pos : start;
        if (from >= Length)
            return -1;
        var idx = Data.AsSpan(from, Length - from).IndexOf(pattern);
        return idx < 0 ? -1 : from + idx;
    }
}

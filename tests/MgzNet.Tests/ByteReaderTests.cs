using MgzNet;

namespace MgzNet.Tests;

public class ByteReaderTests
{
    [Fact]
    public void ReadsLittleEndianPrimitives()
    {
        var r = new ByteReader([0x01, 0x00, 0xFF, 0xFF, 0x00, 0x00, 0x80, 0x3F]);
        Assert.Equal((ushort)1, r.ReadU16());
        Assert.Equal((short)-1, r.ReadI16());
        Assert.Equal(1.0f, r.ReadF32());
        Assert.Equal(8, r.Pos);
    }

    [Fact]
    public void SkipSupportsNegativeAndFindDoesNotMovePos()
    {
        var r = new ByteReader([0xAA, 0xBB, 0xCC, 0xBB, 0xCC]);
        r.Skip(3);
        r.Skip(-2);
        Assert.Equal(1, r.Pos);
        Assert.Equal(1, r.Find([0xBB, 0xCC]));
        Assert.Equal(3, r.Find([0xBB, 0xCC], 2));
        Assert.Equal(-1, r.Find([0xEE]));
        Assert.Equal(1, r.Pos);
    }

    [Fact]
    public void ReadPastEndThrows()
    {
        var r = new ByteReader([0x00]);
        var ex = Assert.Throws<MgzParseException>(() => r.ReadI32());
        Assert.Equal(0, ex.Position);
    }
}

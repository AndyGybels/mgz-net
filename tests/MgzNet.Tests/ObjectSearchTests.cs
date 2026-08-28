using MgzNet.Fast;

namespace MgzNet.Tests;

public class ObjectSearchTests
{
    [Fact]
    public void FindsObjectPattern()
    {
        // class=0x1E player=2, next two bytes != FFFF/0000, 4 any, FFFFFFFF, non-FF
        byte[] buf = [0x00, 0x1E, 0x02, 0x12, 0x34, 0xAA, 0xBB, 0xFF, 0xFF, 0xFF, 0xFF, 0x00, 0x00];
        Assert.Equal(1, ObjectSearch.FindObjectStart(buf, 0, buf.Length, 2));
        Assert.Equal(-1, ObjectSearch.FindObjectStart(buf, 0, buf.Length, 3)); // wrong player
    }

    [Fact]
    public void RejectsExcludedPrefixes()
    {
        byte[] ffff = [0x1E, 0x02, 0xFF, 0xFF, 0xAA, 0xBB, 0xFF, 0xFF, 0xFF, 0xFF, 0x00];
        Assert.Equal(-1, ObjectSearch.FindObjectStart(ffff, 0, ffff.Length, 2));
        byte[] zeros = [0x1E, 0x02, 0x00, 0x00, 0xAA, 0xBB, 0xFF, 0xFF, 0xFF, 0xFF, 0x00];
        Assert.Equal(-1, ObjectSearch.FindObjectStart(zeros, 0, zeros.Length, 2));
    }

    [Fact]
    public void TrailingFfRejected()
    {
        byte[] buf = [0x1E, 0x02, 0x12, 0x34, 0xAA, 0xBB, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF];
        Assert.Equal(-1, ObjectSearch.FindObjectStart(buf, 0, buf.Length, 2));
    }
}

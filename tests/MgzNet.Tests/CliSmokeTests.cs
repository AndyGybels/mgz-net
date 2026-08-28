namespace MgzNet.Tests;

public class CliSmokeTests
{
    [Fact]
    public void ParseHeaderEmitsJson()
    {
        var sw = new StringWriter();
        var rc = Cli.Program.RunParseHeader([Oracle.RecPath("de-13.34.aoe2record")], sw);
        Assert.Equal(0, rc);
        Assert.Contains("\"DE\"", sw.ToString());
    }

    [Fact]
    public void ParseBodyEmitsJsonLines()
    {
        var sw = new StringWriter();
        var rc = Cli.Program.RunParseBody([Oracle.RecPath("small.mgz")], sw);
        Assert.Equal(0, rc);
        var firstLine = sw.ToString().Split('\n')[0];
        Assert.Contains("\"op\"", firstLine);
    }

    [Fact]
    public void ExtractWritesHeaderAndBody()
    {
        var dir = Directory.CreateTempSubdirectory("mgznet-extract");
        try
        {
            var sw = new StringWriter();
            var headerPath = Path.Combine(dir.FullName, "out.header.bin");
            var bodyPath = Path.Combine(dir.FullName, "out.body.bin");
            var rc = Cli.Program.RunExtract(
                [Oracle.RecPath("small.mgz"), "--header", headerPath, "--body", bodyPath], sw);
            Assert.Equal(0, rc);
            Assert.True(new FileInfo(headerPath).Length > 8);
            Assert.True(new FileInfo(bodyPath).Length > 0);
        }
        finally
        {
            dir.Delete(recursive: true);
        }
    }

    [Fact]
    public void DumpPrintsHex()
    {
        var sw = new StringWriter();
        var rc = Cli.Program.RunDump(
            [Oracle.RecPath("small.mgz"), "header", "--offset", "0", "--length", "32"], sw);
        Assert.Equal(0, rc);
        Assert.Contains("00000000", sw.ToString());
    }

    [Fact]
    public void MissingFileFails()
        => Assert.Equal(1, Cli.Program.RunParseHeader(["/nonexistent"], new StringWriter()));
}

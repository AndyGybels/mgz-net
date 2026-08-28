using System.Buffers.Binary;
using System.IO.Compression;
using System.Text.Json;
using MgzNet.Fast;

namespace MgzNet.Cli;

public static class Program
{
    public static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.Error.WriteLine(
                "usage: mgznet <parse-header|parse-body|extract|dump> <file> [options]");
            return 1;
        }
        var rest = args[1..];
        return args[0] switch
        {
            "parse-header" => RunParseHeader(rest, Console.Out),
            "parse-body" => RunParseBody(rest, Console.Out),
            "extract" => RunExtract(rest, Console.Out),
            "dump" => RunDump(rest, Console.Out),
            _ => Fail($"unknown command: {args[0]}"),
        };
    }

    private static int Fail(string message)
    {
        Console.Error.WriteLine($"Error: {message}");
        return 1;
    }

    /// <summary>parse-header &lt;file&gt; [-o out.json] [--indent]</summary>
    public static int RunParseHeader(string[] args, TextWriter stdout)
    {
        if (args.Length == 0)
            return Fail("parse-header requires a file argument");
        var path = args[0];
        string? outPath = null;
        var indent = false;
        for (var i = 1; i < args.Length; i++)
        {
            if (args[i] == "-o" && i + 1 < args.Length)
                outPath = args[++i];
            else if (args[i] == "--indent")
                indent = true;
        }
        if (!File.Exists(path))
            return Fail($"file not found: {path}");
        try
        {
            using var f = File.OpenRead(path);
            var header = HeaderParser.Parse(f);
            var json = JsonSerializer.Serialize(header, JsonOutput.Options(indent));
            if (outPath is not null)
                File.WriteAllText(outPath, json);
            else
                stdout.WriteLine(json);
            return 0;
        }
        catch (MgzParseException e)
        {
            return Fail($"could not parse header: {e.Message} (position {e.Position})");
        }
    }

    /// <summary>parse-body &lt;file&gt; [--body-only] [--indent]</summary>
    public static int RunParseBody(string[] args, TextWriter stdout)
    {
        if (args.Length == 0)
            return Fail("parse-body requires a file argument");
        var path = args[0];
        var bodyOnly = args.Contains("--body-only");
        var indent = args.Contains("--indent");
        if (!File.Exists(path))
            return Fail($"file not found: {path}");
        try
        {
            using var f = File.OpenRead(path);
            if (!bodyOnly)
                HeaderParser.Decompress(f); // skip the header block of a full recording
            var options = JsonOutput.Options(indent);
            foreach (var (op, payload) in BodyParser.Parse(f))
            {
                var record = new Dictionary<string, object?> { ["op"] = op.ToString().ToUpperInvariant() };
                if (payload is not null)
                    record["payload"] = payload;
                stdout.WriteLine(JsonSerializer.Serialize(record, options));
            }
            return 0;
        }
        catch (MgzParseException e)
        {
            return Fail($"could not parse body: {e.Message} (position {e.Position})");
        }
    }

    /// <summary>extract &lt;file&gt; [--header PATH] [--body PATH]</summary>
    public static int RunExtract(string[] args, TextWriter stdout)
    {
        if (args.Length == 0)
            return Fail("extract requires a file argument");
        var path = args[0];
        string? headerPath = null;
        string? bodyPath = null;
        for (var i = 1; i < args.Length; i++)
        {
            if (args[i] == "--header" && i + 1 < args.Length)
                headerPath = args[++i];
            else if (args[i] == "--body" && i + 1 < args.Length)
                bodyPath = args[++i];
        }
        if (!File.Exists(path))
            return Fail($"file not found: {path}");

        var stem = Path.GetFileNameWithoutExtension(path);
        var baseDir = Path.GetDirectoryName(Path.GetFullPath(path))!;
        headerPath ??= Path.Combine(baseDir, stem + ".header.bin");
        bodyPath ??= Path.Combine(baseDir, stem + ".body.bin");

        var raw = File.ReadAllBytes(path);
        if (raw.Length < 8)
            return Fail("file too small to be a recording");
        var headerLength = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(raw));
        if (headerLength > raw.Length)
            return Fail($"header_length ({headerLength}) exceeds file size ({raw.Length})");

        // Peek at the next 4 bytes to decide whether the chapter address is present.
        var check = BinaryPrimitives.ReadUInt32LittleEndian(raw.AsSpan(4));
        var hasChapterAddress = check < 100_000_000;
        var compressed = hasChapterAddress ? raw[8..headerLength] : raw[4..headerLength];

        byte[] decompressed;
        try
        {
            using var deflate = new DeflateStream(new MemoryStream(compressed), CompressionMode.Decompress);
            using var output = new MemoryStream();
            deflate.CopyTo(output);
            decompressed = output.ToArray();
        }
        catch (InvalidDataException e)
        {
            return Fail($"failed to decompress header: {e.Message}");
        }

        // Reassemble: 4-byte length field + optional chapter address + decompressed content.
        using (var headerOut = File.Create(headerPath))
        {
            headerOut.Write(raw, 0, hasChapterAddress ? 8 : 4);
            headerOut.Write(decompressed);
        }
        File.WriteAllBytes(bodyPath, raw[headerLength..]);

        stdout.WriteLine($"Header ({(hasChapterAddress ? 8 : 4) + decompressed.Length} bytes) -> {headerPath}");
        stdout.WriteLine($"Body   ({raw.Length - headerLength} bytes)  -> {bodyPath}");
        return 0;
    }

    /// <summary>dump &lt;file&gt; &lt;header|body&gt; [--offset N] [--length N]</summary>
    public static int RunDump(string[] args, TextWriter stdout)
    {
        if (args.Length < 2)
            return Fail("dump requires a file and a section (header|body)");
        var path = args[0];
        var section = args[1];
        var offset = 0;
        var length = 256;
        for (var i = 2; i < args.Length; i++)
        {
            if (args[i] == "--offset" && i + 1 < args.Length)
                offset = ParseNumber(args[++i]);
            else if (args[i] == "--length" && i + 1 < args.Length)
                length = ParseNumber(args[++i]);
        }
        if (!File.Exists(path))
            return Fail($"file not found: {path}");
        if (section is not ("header" or "body"))
            return Fail($"unknown section: {section} (expected header or body)");

        byte[] data;
        using (var f = File.OpenRead(path))
        {
            var (header, _) = HeaderParser.Decompress(f);
            if (section == "header")
            {
                data = header.Data[..header.Length];
            }
            else
            {
                using var body = new MemoryStream();
                f.CopyTo(body);
                data = body.ToArray();
            }
        }
        if (offset >= data.Length)
            return Fail($"offset {offset} beyond {section} size {data.Length}");
        var end = Math.Min(offset + length, data.Length);
        for (var i = offset; i < end; i += 16)
        {
            var chunk = data[i..Math.Min(i + 16, end)];
            var hex = string.Join(' ', chunk.Select(b => b.ToString("x2")));
            var ascii = new string(chunk.Select(b => b is >= 32 and < 127 ? (char)b : '.').ToArray());
            stdout.WriteLine($"{i:x8}  {hex,-47}  {ascii}");
        }
        return 0;
    }

    private static int ParseNumber(string s) =>
        s.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
            ? Convert.ToInt32(s[2..], 16)
            : int.Parse(s);
}

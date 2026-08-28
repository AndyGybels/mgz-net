using System.IO.Compression;

namespace MgzNet.Processing;

/// <summary>Zip auto-detection and rec extraction (mirrors upstream load_mgz_bytes).</summary>
internal static class RecArchive
{
    private static readonly string[] RecExtensions = [".aoe2record", ".mgz", ".mgx", ".mgl"];

    /// <summary>
    /// Return the raw recording bytes: unwraps a zip archive (preferring an
    /// entry with a known recording extension, falling back to the first
    /// entry), passes anything else through unchanged.
    /// </summary>
    public static byte[] ExtractRecBytes(byte[] data)
    {
        if (data.Length < 4 || data[0] != (byte)'P' || data[1] != (byte)'K')
            return data;

        using var zip = new ZipArchive(new MemoryStream(data), ZipArchiveMode.Read);
        var entry = zip.Entries
                        .FirstOrDefault(e => RecExtensions.Contains(
                            Path.GetExtension(e.Name), StringComparer.OrdinalIgnoreCase))
                    ?? zip.Entries.FirstOrDefault()
                    ?? throw new InvalidDataException("zip archive is empty");
        using var stream = entry.Open();
        using var output = new MemoryStream(checked((int)entry.Length));
        stream.CopyTo(output);
        return output.ToArray();
    }
}

namespace MgzNet.Processing;

/// <summary>A recording to process: either raw/zipped bytes or a URL to download.</summary>
public sealed record RecJob
{
    /// <summary>Caller-supplied identifier, echoed on the matching <see cref="RecResult"/>.</summary>
    public required string Id { get; init; }

    public Uri? Url { get; init; }
    public byte[]? Bytes { get; init; }

    public static RecJob FromUrl(string id, string url) => new() { Id = id, Url = new Uri(url) };

    public static RecJob FromUrl(string id, Uri url) => new() { Id = id, Url = url };

    public static RecJob FromBytes(string id, byte[] bytes) => new() { Id = id, Bytes = bytes };
}

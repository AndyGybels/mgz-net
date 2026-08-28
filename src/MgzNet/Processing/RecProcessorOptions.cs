namespace MgzNet.Processing;

/// <summary>Configuration for <see cref="RecProcessor"/>.</summary>
public sealed record RecProcessorOptions
{
    /// <summary>
    /// Client used for URL jobs. When null, a shared internal client is created
    /// on first use. A caller-supplied client is never disposed by the processor.
    /// </summary>
    public HttpClient? HttpClient { get; set; }

    /// <summary>Concurrent download/unzip workers.</summary>
    public int FetchConcurrency { get; set; } = 2;

    /// <summary>Concurrent parse workers.</summary>
    public int ParseConcurrency { get; set; } = Math.Max(1, Environment.ProcessorCount / 2);

    /// <summary>Bound of the input queue; EnqueueAsync waits when it is full.</summary>
    public int QueueCapacity { get; set; } = 64;

    /// <summary>
    /// Bound of the fetched-bytes buffer between the fetch and parse stages
    /// (the "double buffer"). Defaults to 2x ParseConcurrency so downloads
    /// stay ahead of the parsers without hoarding memory.
    /// </summary>
    public int? BufferCapacity { get; set; }

    /// <summary>
    /// When set, each result also carries the body events matching this filter
    /// (see <see cref="MgzNet.Fast.BodyParser.Parse(Stream, OperationTypes)"/>).
    /// Null parses the header only.
    /// </summary>
    public OperationTypes? BodyFilter { get; set; }
}

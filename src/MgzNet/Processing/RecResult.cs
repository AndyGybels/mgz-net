namespace MgzNet.Processing;

/// <summary>The outcome of processing one <see cref="RecJob"/>.</summary>
public sealed record RecResult
{
    /// <summary>The Id of the job this result answers.</summary>
    public required string Id { get; init; }

    /// <summary>Parsed header, or null when <see cref="Error"/> is set.</summary>
    public Header? Header { get; init; }

    /// <summary>
    /// Body events, present only when <see cref="RecProcessorOptions.BodyFilter"/>
    /// was configured and parsing succeeded.
    /// </summary>
    public IReadOnlyList<BodyEvent>? Events { get; init; }

    /// <summary>The failure for this job (download, unzip, or parse); null on success.</summary>
    public Exception? Error { get; init; }

    public bool Success => Error is null;

    /// <summary>
    /// The player actions from <see cref="Events"/> in analysis-friendly shape
    /// (game time, location, units, type ids). Empty unless the processor's
    /// BodyFilter includes <see cref="OperationTypes.Actions"/>.
    /// </summary>
    public IEnumerable<AoeAction> Actions => Events?.ToActions() ?? [];

    /// <summary>
    /// Classify each player's opening strategy. Requires a successful parse
    /// with a BodyFilter that includes <see cref="OperationTypes.Actions"/>.
    /// </summary>
    public IReadOnlyList<Analysis.PlayerOpening> AnalyzeOpenings()
    {
        if (Header is null || Events is null)
            throw new InvalidOperationException(
                "openings need a parsed header and action events (set RecProcessorOptions.BodyFilter to include Actions)");
        return Analysis.OpeningAnalyzer.Analyze(Header, Actions);
    }
}

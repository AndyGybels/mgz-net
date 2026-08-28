using System.Threading.Channels;
using MgzNet.Fast;

namespace MgzNet.Processing;

/// <summary>
/// Pipelined recording processor. Jobs enqueued via <see cref="EnqueueAsync"/>
/// flow through concurrent fetch workers (download / unzip) into a bounded
/// buffer, and parse workers drain that buffer while the next recordings are
/// still being fetched (double buffering). Finished recordings stream out of
/// <see cref="Completed"/> as they complete, tagged with their job Id; the
/// stream ends only when the processor is disposed.
/// </summary>
public sealed class RecProcessor : IAsyncDisposable
{
    private readonly RecProcessorOptions _options;
    private readonly Channel<RecJob> _input;
    private readonly Channel<Fetched> _fetched;
    private readonly Channel<RecResult> _results;
    private readonly CancellationTokenSource _cts = new();
    private readonly Task _pipeline;
    private HttpClient? _ownedHttpClient;

    private sealed record Fetched(RecJob Job, byte[]? RecBytes, Exception? Error);

    public RecProcessor(RecProcessorOptions? options = null)
    {
        _options = options ?? new RecProcessorOptions();
        var bufferCapacity = _options.BufferCapacity ?? Math.Max(2, _options.ParseConcurrency * 2);
        _input = Channel.CreateBounded<RecJob>(new BoundedChannelOptions(_options.QueueCapacity)
        {
            SingleReader = false,
            SingleWriter = false,
        });
        _fetched = Channel.CreateBounded<Fetched>(new BoundedChannelOptions(bufferCapacity)
        {
            SingleReader = false,
            SingleWriter = false,
        });
        _results = Channel.CreateUnbounded<RecResult>();

        var fetchers = Enumerable.Range(0, Math.Max(1, _options.FetchConcurrency))
            .Select(_ => Task.Run(() => FetchLoopAsync(_cts.Token)))
            .ToArray();
        var parsers = Enumerable.Range(0, Math.Max(1, _options.ParseConcurrency))
            .Select(_ => Task.Run(() => ParseLoopAsync(_cts.Token)))
            .ToArray();
        _pipeline = Task.WhenAll(fetchers.Concat(parsers));
    }

    /// <summary>
    /// Queue a recording for processing. Waits when the input queue is full
    /// (backpressure); throws after the processor is disposed.
    /// </summary>
    public ValueTask EnqueueAsync(RecJob job, CancellationToken cancellationToken = default)
    {
        if (job.Bytes is null && job.Url is null)
            throw new ArgumentException("job must carry Bytes or a Url", nameof(job));
        return _input.Writer.WriteAsync(job, cancellationToken);
    }

    /// <summary>
    /// Finished recordings, in completion order, tagged with their job Id.
    /// The stream idles while no work is pending and ends when the processor
    /// is disposed. Each result is delivered to exactly one consumer.
    /// </summary>
    public IAsyncEnumerable<RecResult> Completed => _results.Reader.ReadAllAsync();

    private async Task FetchLoopAsync(CancellationToken ct)
    {
        await foreach (var job in _input.Reader.ReadAllAsync(ct))
        {
            Fetched fetched;
            try
            {
                var raw = job.Bytes ?? await DownloadAsync(job.Url!, ct);
                fetched = new Fetched(job, RecArchive.ExtractRecBytes(raw), null);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception e)
            {
                fetched = new Fetched(job, null, e);
            }
            await _fetched.Writer.WriteAsync(fetched, ct);
        }
    }

    private async Task ParseLoopAsync(CancellationToken ct)
    {
        await foreach (var fetched in _fetched.Reader.ReadAllAsync(ct))
        {
            RecResult result;
            if (fetched.Error is not null)
            {
                result = new RecResult { Id = fetched.Job.Id, Error = fetched.Error };
            }
            else
            {
                try
                {
                    using var stream = new MemoryStream(fetched.RecBytes!);
                    var header = HeaderParser.Parse(stream);
                    List<BodyEvent>? events = null;
                    if (_options.BodyFilter is { } filter)
                    {
                        events = new List<BodyEvent>();
                        foreach (var e in BodyParser.Parse(stream, filter))
                        {
                            ct.ThrowIfCancellationRequested();
                            events.Add(e);
                        }
                    }
                    result = new RecResult { Id = fetched.Job.Id, Header = header, Events = events };
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception e)
                {
                    result = new RecResult { Id = fetched.Job.Id, Error = e };
                }
            }
            await _results.Writer.WriteAsync(result, ct);
        }
    }

    private Task<byte[]> DownloadAsync(Uri url, CancellationToken ct)
    {
        var client = _options.HttpClient
                     ?? LazyInitializer.EnsureInitialized(ref _ownedHttpClient, () => new HttpClient());
        return client.GetByteArrayAsync(url, ct);
    }

    /// <summary>
    /// Stop the pipeline: no further jobs are accepted, in-flight work is
    /// cancelled, and <see cref="Completed"/> ends after yielding whatever
    /// already finished.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        _input.Writer.TryComplete();
        _cts.Cancel();
        try
        {
            await _pipeline.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // expected on cancellation
        }
        _results.Writer.TryComplete();
        _ownedHttpClient?.Dispose();
        _cts.Dispose();
    }
}

using System.IO.Compression;
using System.Net;
using MgzNet;
using MgzNet.Processing;

namespace MgzNet.Tests;

public class RecProcessorTests
{
    private static byte[] Rec(string name) => File.ReadAllBytes(Oracle.RecPath(name));

    private static byte[] Zip(string entryName, byte[] content)
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var entry = zip.CreateEntry(entryName).Open();
            entry.Write(content);
        }
        return ms.ToArray();
    }

    private static async Task<List<RecResult>> TakeAsync(IAsyncEnumerable<RecResult> source, int count)
    {
        var results = new List<RecResult>();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await foreach (var r in source.WithCancellation(cts.Token))
        {
            results.Add(r);
            if (results.Count == count)
                break;
        }
        return results;
    }

    [Fact]
    public async Task ProcessesRawBytes()
    {
        await using var processor = new RecProcessor();
        await processor.EnqueueAsync(RecJob.FromBytes("a", Rec("small.mgz")));
        var results = await TakeAsync(processor.Completed, 1);
        Assert.True(results[0].Success, results[0].Error?.ToString());
        Assert.Equal("a", results[0].Id);
        Assert.Equal(GameVersion.UserPatch15, results[0].Header!.Version);
        Assert.Null(results[0].Events); // no BodyFilter configured
    }

    [Fact]
    public async Task ProcessesZippedBytes()
    {
        await using var processor = new RecProcessor();
        await processor.EnqueueAsync(RecJob.FromBytes("z", Zip("match.aoe2record", Rec("de-13.34.aoe2record"))));
        var results = await TakeAsync(processor.Completed, 1);
        Assert.True(results[0].Success, results[0].Error?.ToString());
        Assert.Equal(GameVersion.DE, results[0].Header!.Version);
    }

    [Fact]
    public async Task ProcessesUrlJobsThroughHttpClient()
    {
        var handler = new FakeHandler(_ => Zip("rec.mgz", Rec("small.mgz")));
        await using var processor = new RecProcessor(new RecProcessorOptions
        {
            HttpClient = new HttpClient(handler),
        });
        await processor.EnqueueAsync(RecJob.FromUrl("u", "https://example.test/rec.zip"));
        var results = await TakeAsync(processor.Completed, 1);
        Assert.True(results[0].Success, results[0].Error?.ToString());
        Assert.Equal(GameVersion.UserPatch15, results[0].Header!.Version);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task BodyFilterProducesTimedEvents()
    {
        await using var processor = new RecProcessor(new RecProcessorOptions
        {
            BodyFilter = OperationTypes.Actions,
        });
        await processor.EnqueueAsync(RecJob.FromBytes("a", Rec("small.mgz")));
        var results = await TakeAsync(processor.Completed, 1);
        Assert.True(results[0].Success, results[0].Error?.ToString());
        Assert.NotNull(results[0].Events);
        Assert.Equal(4203, results[0].Events!.Count); // oracle ACTION count for small.mgz
        Assert.True(results[0].Events![^1].TimeMs > 0);
    }

    [Fact]
    public async Task BadRecYieldsErrorWithoutStoppingPipeline()
    {
        await using var processor = new RecProcessor();
        await processor.EnqueueAsync(RecJob.FromBytes("bad", [1, 2, 3, 4, 5, 6, 7, 8, 9]));
        await processor.EnqueueAsync(RecJob.FromBytes("good", Rec("small.mgz")));
        var results = await TakeAsync(processor.Completed, 2);
        var bad = results.Single(r => r.Id == "bad");
        var good = results.Single(r => r.Id == "good");
        Assert.False(bad.Success);
        Assert.NotNull(bad.Error);
        Assert.True(good.Success, good.Error?.ToString());
    }

    [Fact]
    public async Task FailedDownloadYieldsError()
    {
        var handler = new FakeHandler(_ => throw new HttpRequestException("boom"));
        await using var processor = new RecProcessor(new RecProcessorOptions
        {
            HttpClient = new HttpClient(handler),
        });
        await processor.EnqueueAsync(RecJob.FromUrl("u", "https://example.test/rec.zip"));
        var results = await TakeAsync(processor.Completed, 1);
        Assert.False(results[0].Success);
        Assert.IsType<HttpRequestException>(results[0].Error);
    }

    [Fact]
    public async Task ManyJobsAllComeBackExactlyOnce()
    {
        await using var processor = new RecProcessor();
        var bytes = Rec("small.mgz");
        for (var i = 0; i < 12; i++)
            await processor.EnqueueAsync(RecJob.FromBytes($"job-{i}", bytes));
        var results = await TakeAsync(processor.Completed, 12);
        Assert.Equal(12, results.Select(r => r.Id).Distinct().Count());
        Assert.All(results, r => Assert.True(r.Success, r.Error?.ToString()));
    }

    [Fact]
    public async Task DisposeEndsCompletedStream()
    {
        var processor = new RecProcessor();
        await processor.EnqueueAsync(RecJob.FromBytes("a", Rec("small.mgz")));
        var consumer = Task.Run(async () =>
        {
            var seen = 0;
            await foreach (var _ in processor.Completed)
                seen++;
            return seen; // loop must EXIT after dispose
        });
        await Task.Delay(200); // give the pipeline a beat to finish the job
        await processor.DisposeAsync();
        var seen = await consumer.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.True(seen <= 1);
    }

    [Fact]
    public async Task EnqueueAfterDisposeThrows()
    {
        var processor = new RecProcessor();
        await processor.DisposeAsync();
        await Assert.ThrowsAnyAsync<Exception>(async () =>
            await processor.EnqueueAsync(RecJob.FromBytes("late", Rec("small.mgz"))));
    }

    private sealed class FakeHandler(Func<HttpRequestMessage, byte[]> respond) : HttpMessageHandler
    {
        public int Calls;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref Calls);
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(respond(request)),
            };
            return Task.FromResult(response);
        }
    }
}

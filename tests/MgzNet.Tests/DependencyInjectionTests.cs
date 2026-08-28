using System.Net;
using Microsoft.Extensions.DependencyInjection;
using MgzNet;
using MgzNet.Processing;

namespace MgzNet.Tests;

public class DependencyInjectionTests
{
    private static byte[] Rec(string name) => File.ReadAllBytes(Oracle.RecPath(name));

    private static async Task<RecResult> ProcessOneAsync(RecProcessor processor, RecJob job)
    {
        await processor.EnqueueAsync(job);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await foreach (var r in processor.Completed.WithCancellation(cts.Token))
            return r;
        throw new TimeoutException();
    }

    [Fact]
    public async Task AddMgzNetRegistersWorkingSingletonProcessor()
    {
        var services = new ServiceCollection();
        services.AddMgzNet();
        await using var provider = services.BuildServiceProvider();

        var processor = provider.GetRequiredService<RecProcessor>();
        Assert.Same(processor, provider.GetRequiredService<RecProcessor>()); // singleton

        var result = await ProcessOneAsync(processor, RecJob.FromBytes("a", Rec("small.mgz")));
        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal(GameVersion.UserPatch15, result.Header!.Version);
    }

    [Fact]
    public async Task ConfigureDelegateIsApplied()
    {
        var services = new ServiceCollection();
        services.AddMgzNet(options => options.BodyFilter = OperationTypes.Actions);
        await using var provider = services.BuildServiceProvider();

        var processor = provider.GetRequiredService<RecProcessor>();
        var result = await ProcessOneAsync(processor, RecJob.FromBytes("a", Rec("small.mgz")));
        Assert.True(result.Success, result.Error?.ToString());
        Assert.NotNull(result.Events);
        Assert.Equal(4203, result.Events!.Count);
    }

    [Fact]
    public async Task UsesHttpClientFactoryWhenRegistered()
    {
        var handler = new CountingHandler(Rec("small.mgz"));
        var services = new ServiceCollection();
        services.AddHttpClient(MgzNetServiceCollectionExtensions.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(() => handler);
        services.AddMgzNet();
        await using var provider = services.BuildServiceProvider();

        var processor = provider.GetRequiredService<RecProcessor>();
        var result = await ProcessOneAsync(processor, RecJob.FromUrl("u", "https://example.test/rec.zip"));
        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task ExplicitHttpClientInOptionsWinsOverFactory()
    {
        var factoryHandler = new CountingHandler(Rec("small.mgz"));
        var explicitHandler = new CountingHandler(Rec("small.mgz"));
        var services = new ServiceCollection();
        services.AddHttpClient(MgzNetServiceCollectionExtensions.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(() => factoryHandler);
        services.AddMgzNet(options => options.HttpClient = new HttpClient(explicitHandler));
        await using var provider = services.BuildServiceProvider();

        var processor = provider.GetRequiredService<RecProcessor>();
        var result = await ProcessOneAsync(processor, RecJob.FromUrl("u", "https://example.test/rec.zip"));
        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal(1, explicitHandler.Calls);
        Assert.Equal(0, factoryHandler.Calls);
    }

    [Fact]
    public async Task ProviderDisposalEndsCompletedStream()
    {
        var services = new ServiceCollection();
        services.AddMgzNet();
        var provider = services.BuildServiceProvider();
        var processor = provider.GetRequiredService<RecProcessor>();

        var consumer = Task.Run(async () =>
        {
            await foreach (var _ in processor.Completed)
            {
            }
        });
        await provider.DisposeAsync(); // container owns the processor's lifetime
        await consumer.WaitAsync(TimeSpan.FromSeconds(10)); // must complete, not hang
    }

    private sealed class CountingHandler(byte[] payload) : HttpMessageHandler
    {
        public int Calls;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref Calls);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(payload),
            });
        }
    }
}

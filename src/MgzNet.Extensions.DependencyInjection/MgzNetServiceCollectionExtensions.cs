using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using MgzNet.Processing;

// Extension methods live in the Microsoft namespace so `services.AddMgzNet()`
// is discoverable with the usings a host application already has.
namespace Microsoft.Extensions.DependencyInjection;

public static class MgzNetServiceCollectionExtensions
{
    /// <summary>
    /// The named <see cref="HttpClient"/> the processor requests from
    /// <see cref="IHttpClientFactory"/> when one is registered.
    /// </summary>
    public const string HttpClientName = "MgzNet";

    /// <summary>
    /// Register a singleton <see cref="RecProcessor"/>. Options can be set via
    /// <paramref name="configure"/> or the standard options pattern
    /// (<c>services.Configure&lt;RecProcessorOptions&gt;(...)</c>). When no
    /// explicit <see cref="RecProcessorOptions.HttpClient"/> is configured and
    /// an <see cref="IHttpClientFactory"/> is registered, URL jobs use the
    /// factory's "MgzNet" named client. The container disposes the processor
    /// (ending its <see cref="RecProcessor.Completed"/> stream) on shutdown.
    /// </summary>
    public static IServiceCollection AddMgzNet(
        this IServiceCollection services, Action<RecProcessorOptions>? configure = null)
    {
        services.AddOptions();
        if (configure is not null)
            services.Configure(configure);
        services.TryAddSingleton(static provider =>
        {
            var options = provider.GetService<IOptions<RecProcessorOptions>>()?.Value
                          ?? new RecProcessorOptions();
            if (options.HttpClient is null && provider.GetService<IHttpClientFactory>() is { } factory)
                options = options with { HttpClient = factory.CreateClient(HttpClientName) };
            return new RecProcessor(options);
        });
        return services;
    }
}

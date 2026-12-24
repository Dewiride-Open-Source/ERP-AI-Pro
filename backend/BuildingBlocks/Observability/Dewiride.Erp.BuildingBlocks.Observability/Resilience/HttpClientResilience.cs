using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Http.Resilience;
using OpenTelemetry.Metrics;

namespace Dewiride.Erp.BuildingBlocks.Observability.Resilience;

// Retrying a POST, PUT, PATCH or DELETE could apply a change twice, so only safe methods are retried; the rest of the
// standard pipeline (rate limiter, total and per-attempt timeouts, circuit breaker) applies to every method. The defaults
// register one pipeline for every client, so it is selected per scheme, host and port: a failing dependency opens only
// its own circuit and spends only its own concurrency permits.
public static class HttpClientResilience
{
    public const string ResilienceMeter = "Polly";

    public static IHostApplicationBuilder AddErpHttpClientDefaults(this IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.ConfigureHttpClientDefaults(http => http.AddStandardResilienceHandler(options => options.Retry.DisableForUnsafeHttpMethods()).SelectPipelineByAuthority());
        builder.Services.ConfigureOpenTelemetryMeterProvider(metrics => metrics.AddMeter(ResilienceMeter));

        return builder;
    }

    // The standard pipeline allows an attempt 10 seconds and a request 30, too little for one that sends megabytes. The client gets
    // the same pipeline with this limit instead, on its own, so its failures open no circuit of the other clients.
    public static IHttpClientBuilder AllowRequestsUpTo(this IHttpClientBuilder builder, TimeSpan limit)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(limit, TimeSpan.Zero);

#pragma warning disable EXTEXP0001 // Microsoft Learn's way to give one client a pipeline of its own instead of the defaults of every client, both of which would otherwise run.
        builder.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001
        builder
            .AddStandardResilienceHandler(options =>
            {
                options.Retry.DisableForUnsafeHttpMethods();
                options.TotalRequestTimeout.Timeout = limit;
                options.AttemptTimeout.Timeout = limit;
                options.CircuitBreaker.SamplingDuration = 2 * limit;
            })
            .SelectPipelineByAuthority();

        return builder;
    }
}

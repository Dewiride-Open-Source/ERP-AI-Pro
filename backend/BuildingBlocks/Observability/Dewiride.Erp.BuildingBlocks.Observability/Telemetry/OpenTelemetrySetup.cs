using Dewiride.Erp.BuildingBlocks.Configuration.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Dewiride.Erp.BuildingBlocks.Observability.Telemetry;

public static class OpenTelemetrySetup
{
    public const string ActivitySourcePrefix = "Dewiride.Erp";

    public const string OtlpEndpointVariable = "OTEL_EXPORTER_OTLP_ENDPOINT";

    private const string RequestLinesLogCategory = "Microsoft.AspNetCore.Hosting.Diagnostics";

    public static IHostApplicationBuilder AddErpTelemetry(this IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var serviceName = builder.Configuration[$"{ErpHostOptions.SectionName}:ApplicationName"] ?? new ErpHostOptions().ApplicationName;

        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;
        });

        if (!builder.Environment.IsDevelopment())
        {
            builder.Logging.AddJsonConsole(console =>
            {
                console.IncludeScopes = true;
                console.UseUtcTimestamp = true;
                console.TimestampFormat = "O";
            });
        }

        // The request lines print the query string, which carries the token of an attachment's download link. The configured
        // log level rules are added before this one, so it wins over any rule for the same or a shorter category; only a rule
        // configured for one logging provider would override it, for that provider.
        builder.Logging.AddFilter(RequestLinesLogCategory, LogLevel.Warning);

        builder.Services.AddSingleton<ErpResourceDetector>();
        var telemetry = builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService(serviceName, autoGenerateServiceInstanceId: false, serviceInstanceId: Environment.MachineName)
                .AddDetector(provider => provider.GetRequiredService<ErpResourceDetector>()))
            .WithMetrics(metrics => metrics.AddMeter([.. TelemetryMeters.Names]))
            .WithTracing(tracing => tracing
                .AddAspNetCoreInstrumentation(options => options.Filter = context => !context.Request.Path.StartsWithSegments("/healthz", StringComparison.OrdinalIgnoreCase))
                .AddHttpClientInstrumentation()
                .AddSource($"{ActivitySourcePrefix}.*"));

        if (!string.IsNullOrWhiteSpace(builder.Configuration[OtlpEndpointVariable]))
        {
            telemetry.UseOtlpExporter();
        }

        return builder;
    }
}

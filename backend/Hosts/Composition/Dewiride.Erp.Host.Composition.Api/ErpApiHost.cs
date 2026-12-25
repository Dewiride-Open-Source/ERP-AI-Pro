using System.Reflection;
using Dewiride.Erp.BuildingBlocks.Authentication;
using Dewiride.Erp.BuildingBlocks.Endpoints;
using Dewiride.Erp.BuildingBlocks.Jobs;
using Dewiride.Erp.BuildingBlocks.Modules;
using Dewiride.Erp.BuildingBlocks.Observability.Health;
using Dewiride.Erp.BuildingBlocks.Observability.Telemetry;
using Dewiride.Erp.Host.Composition.Api.OpenApi;
using Dewiride.Erp.Host.Composition.Api.Pipeline;
using Microsoft.AspNetCore.Builder;

namespace Dewiride.Erp.Host.Composition.Api;

// The API of any module list. The program that calls it registers the OpenAPI document itself (ErpOpenApiDocument) and starts
// the job runner by calling this alone: the migrator and the test database host compose the same modules without it.
public static class ErpApiHost
{
    public static WebApplicationBuilder AddErpApi(this WebApplicationBuilder builder, Assembly hostAssembly, IReadOnlyList<IModule> modules)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.AddErpPlatform(hostAssembly, modules);
        builder.AddErpTelemetry();
        builder.AddErpHealthChecks();
        builder.AddErpEndpoints();
        builder.AddErpAuthentication();
        builder.AddRequestPipeline();
        builder.AddErpJobRunner();

        return builder;
    }

    public static WebApplication UseErpApi(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.UseRequestPipeline();
        app.MapErpHealthChecks();
        app.MapErpOpenApi();
        app.MapErpAuthEndpoints();
        app.MapModules();

        return app;
    }
}

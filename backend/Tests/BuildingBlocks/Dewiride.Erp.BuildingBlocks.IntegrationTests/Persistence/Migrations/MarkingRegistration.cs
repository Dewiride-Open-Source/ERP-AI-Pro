using Dewiride.Erp.BuildingBlocks.IntegrationTests.Persistence.Sample;
using Dewiride.Erp.BuildingBlocks.Persistence.Migrations;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Persistence.Migrations;

internal static class MarkingRegistration
{
    public const string Id = "20261226090000_MarkSamples";

    public static IServiceCollection AddMarking(this IServiceCollection services, int? cutOffInStep = null) =>
        services.AddSingleton(new MarkingLog(cutOffInStep)).AddCodeMigration<MarkSamples>(Id, SampleDbContext.SchemaName);
}

using Dewiride.Erp.BuildingBlocks.Persistence.Migrations;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Host.Migrator.IntegrationTests.Migrations;

public sealed class RecordingMigration(RunRecorder recorder, DatabaseMigrator migrator) : ICodeMigration
{
    public const string Id = "20261226090000_RecordingMigration";

    public async Task<bool> StepAsync(DbContext context, CancellationToken cancellationToken)
    {
        var status = await migrator.GetStatusAsync(cancellationToken);
        recorder.Record($"{nameof(RecordingMigration)}:{status.Sum(schema => schema.Pending.Count)}");

        return true;
    }
}

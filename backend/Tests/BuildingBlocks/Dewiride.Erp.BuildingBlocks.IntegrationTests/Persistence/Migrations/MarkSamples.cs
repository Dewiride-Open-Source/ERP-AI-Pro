using Dewiride.Erp.BuildingBlocks.Persistence.Migrations;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Persistence.Migrations;

// Adds a mark to the name of one sample a step, so a name marked twice or not at all tells of a step that ran again or was lost.
public sealed class MarkSamples(MarkingLog log) : ICodeMigration
{
    public async Task<bool> StepAsync(DbContext context, CancellationToken cancellationToken)
    {
        var marked = await context.Database.ExecuteSqlRawAsync("UPDATE TOP (1) [test_sample].[Samples] SET [Name] = [Name] + N'+' WHERE [Name] NOT LIKE N'%+'", cancellationToken);
        log.Step();

        return marked == 0;
    }
}

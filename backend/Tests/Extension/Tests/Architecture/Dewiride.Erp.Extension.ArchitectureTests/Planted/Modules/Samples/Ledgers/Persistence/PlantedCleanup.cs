using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Extension.ArchitectureTests.Planted.Modules.Samples.Ledgers.Persistence;

public static class PlantedCleanup
{
    public static Task<int> RunAsync(DbContext context, CancellationToken cancellationToken) =>
        context.Database.ExecuteSqlAsync($"DELETE FROM samples_ledgers.Ledgers", cancellationToken);
}

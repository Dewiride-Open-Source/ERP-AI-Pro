using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Extension.ArchitectureTests.Planted.Modules.Samples.Ledgers.Domain;

public sealed class PlantedLedger(DbContext context)
{
    public DbContext Context { get; } = context;
}

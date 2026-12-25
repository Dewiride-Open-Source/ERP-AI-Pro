using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Extension.ArchitectureTests.Planted.Modules.Samples.Ledgers.Endpoints;

public sealed class PlantedEndpoints(DbContext context)
{
    public DbContext Context { get; } = context;
}

using Dewiride.Erp.BuildingBlocks.Persistence;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.Persistence;

internal sealed class CoreDbContext(DbContextOptions<CoreDbContext> options) : ModuleDbContext(options, SchemaName)
{
    public const string SchemaName = "clients_core";

    public DbSet<Client> Clients => Set<Client>();
}

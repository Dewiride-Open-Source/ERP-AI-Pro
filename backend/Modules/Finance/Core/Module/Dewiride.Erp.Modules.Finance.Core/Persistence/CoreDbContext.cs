using Dewiride.Erp.BuildingBlocks.Persistence;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Domain;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Finance.Core.Persistence;

internal sealed class CoreDbContext(DbContextOptions<CoreDbContext> options) : ModuleDbContext(options, SchemaName)
{
    public const string SchemaName = "finance_core";

    public DbSet<GstRegistration> GstRegistrations => Set<GstRegistration>();

    public DbSet<LetterOfUndertaking> LettersOfUndertaking => Set<LetterOfUndertaking>();
}

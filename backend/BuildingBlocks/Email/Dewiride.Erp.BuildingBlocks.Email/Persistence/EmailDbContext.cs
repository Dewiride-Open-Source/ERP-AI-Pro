using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.BuildingBlocks.Email.Persistence;

// The context that owns the emails, so its migrations create the table every other context mapping it leaves out of its own. The
// relay, the sending job and the list of emails read it across every module.
internal sealed class EmailDbContext(DbContextOptions<EmailDbContext> options) : ModuleDbContext(options, SchemaName)
{
    public const string SchemaName = EmailTables.Schema;

    public DbSet<EmailMessage> Messages => Set<EmailMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<EmailMessage>().ToTable(EmailTables.Messages, EmailTables.Schema, table => table.ExcludeFromMigrations(false));
    }
}

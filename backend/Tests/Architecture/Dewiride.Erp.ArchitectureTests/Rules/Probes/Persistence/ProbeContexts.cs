using Dewiride.Erp.ArchitectureTests.Rules.Probes.Approvals;
using Dewiride.Erp.BuildingBlocks.Approvals.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Persistence;
using Dewiride.Erp.BuildingBlocks.IntegrationEvents.Persistence;
using Dewiride.Erp.BuildingBlocks.Numbering.Domain;
using Dewiride.Erp.BuildingBlocks.Persistence;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.BuildingBlocks.Persistence.Conventions;
using Dewiride.Erp.BuildingBlocks.Persistence.Protection;
using Dewiride.Erp.Testing.Encryption;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.ArchitectureTests.Rules.Probes.Persistence;

// Contexts built as a module's is, each mapping what one rule on a module's model accepts or refuses, for the rules that would
// otherwise only meet the product's contexts, none of which maps the integration-event tables or a building block's lent ones yet.
public static class ProbeContexts
{
    public sealed class Recording() : ModuleDbContext(Options<Recording>(), SchemaName)
    {
        public const string SchemaName = "probe_ledgers";

        public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

        public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();
    }

    public sealed class OutboxOnly() : ModuleDbContext(Options<OutboxOnly>(), "probe_outboxes")
    {
        public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    }

    public sealed class Remapped() : ModuleDbContext(Options<Remapped>(), SchemaName)
    {
        public const string SchemaName = "probe_remapped";

        public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

        public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<OutboxMessage>().ToTable("Outbox").Property(m => m.Payload).HasColumnType("nvarchar(max)");
            modelBuilder.Entity<ProcessedMessage>().ToTable("Processed");
        }
    }

    public sealed class Rekeyed() : ModuleDbContext(Options<Rekeyed>(), SchemaName)
    {
        public const string SchemaName = "probe_rekeyed";

        public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

        public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<OutboxMessage>().HasIndex(m => m.RelayedAt).HasFilter(null);
            modelBuilder.Entity<ProcessedMessage>().HasKey(m => new { m.Subscriber, m.EventId });
        }
    }

    public sealed class Foreign() : ModuleDbContext(Options<Foreign>(), "probe_foreign")
    {
        public const string BagName = "ProbeBag";

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.SharedTypeEntity<Dictionary<string, object>>(BagName, bag =>
            {
                bag.Property<Guid>("Id");
                bag.HasKey("Id");
            });
        }
    }

    public sealed class Borrowing() : ModuleDbContext(Options<Borrowing>(), "probe_borrowing")
    {
        public DbSet<NumberSeries> NumberSeries => Set<NumberSeries>();

        public DbSet<NumberSeriesYear> NumberSeriesYears => Set<NumberSeriesYear>();

        public DbSet<ApprovalRequest> ApprovalRequests => Set<ApprovalRequest>();

        public DbSet<ApprovalStep> ApprovalSteps => Set<ApprovalStep>();

        public DbSet<EmailMessage> EmailMessages => Set<EmailMessage>();
    }

    public sealed class Renaming() : ModuleDbContext(Options<Renaming>(), "probe_renaming")
    {
        public DbSet<NumberSeries> NumberSeries => Set<NumberSeries>();

        public DbSet<NumberSeriesYear> NumberSeriesYears => Set<NumberSeriesYear>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<NumberSeriesYear>().ToTable("Years", "probe_renaming", table => table.ExcludeFromMigrations());
        }
    }

    public sealed class Creating() : ModuleDbContext(Options<Creating>(), "probe_creating")
    {
        public DbSet<EmailMessage> EmailMessages => Set<EmailMessage>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<EmailMessage>().ToTable(EmailTables.Messages, EmailTables.Schema, table => table.ExcludeFromMigrations(false));
        }
    }

    public sealed class Naming<TLent>() : DbContext(Options<Naming<TLent>>())
        where TLent : class
    {
        public DbSet<TLent> Lent => Set<TLent>();

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            foreach (var idType in typeof(TLent).Assembly.GetTypes().Where(StronglyTypedIdTypes.IsStronglyTypedId))
            {
                configurationBuilder.Properties(idType).HaveConversion(typeof(StronglyTypedIdConverter<>).MakeGenericType(idType));
            }
        }
    }

    public sealed class Approving() : ModuleDbContext(Options<Approving>(), "probe_approving")
    {
        public DbSet<ApprovalRequest> ApprovalRequests => Set<ApprovalRequest>();

        public DbSet<ApprovalStep> ApprovalSteps => Set<ApprovalStep>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ProbeClaim>().RecordChangesAs(ProbeApprovals.ClaimsKey).Property(c => c.Id).ValueGeneratedNever();
            base.OnModelCreating(modelBuilder);
        }
    }

    public sealed class Protecting() : ModuleDbContext(Options<Protecting>(), "probe_payees", TestFieldProtection.CreateProtector(TestFieldProtection.EncryptionKey))
    {
        public const string SharedPurpose = "probe.payees.payees.number";

        public const string StrayPurpose = "probe.other.payees.reference";

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ProbePayee>(payee =>
            {
                payee.Property(p => p.Id).ValueGeneratedNever();
                payee.Property(p => p.Pan).HasMaxLength(10).IsProtected(SharedPurpose);
                payee.Property(p => p.BankAccountNumber).HasMaxLength(34).IsProtected(SharedPurpose);
                payee.Property(p => p.Reference).HasMaxLength(20).IsProtected(StrayPurpose);
            });
            base.OnModelCreating(modelBuilder);
        }
    }

    public sealed class ProbePayee
    {
        public Guid Id { get; set; }

        public string? Pan { get; set; }

        public string? BankAccountNumber { get; set; }

        public string? AadhaarNumber { get; set; }

        public double? AadharNumber { get; set; }

        public string? EmployeePan { get; set; }

        public string? PANNumber { get; set; }

        public long? PayoutAccountNumber { get; set; }

        public int? SalaryAccountNumber { get; set; }

        public string? PanelName { get; set; }

        public string? SpanName { get; set; }

        public string? Reference { get; set; }

        public string? CompanyName { get; set; }

        public bool HasPan { get; set; }
    }

    private static DbContextOptions<TContext> Options<TContext>()
        where TContext : DbContext => new DbContextOptionsBuilder<TContext>().UseSqlServer().Options;
}

using Dewiride.Erp.BuildingBlocks.Encryption.Fields;
using Dewiride.Erp.BuildingBlocks.Kernel.Domain;
using Dewiride.Erp.BuildingBlocks.Persistence;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.BuildingBlocks.Persistence.Protection;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Persistence.Protection;

internal sealed class PayeeContext(IFieldProtector? protector) : ModuleDbContext(Options(), "test_payees", protector)
{
    public const string PanPurpose = "test.payees.payees.pan";

    private static readonly ProtectedPropertyQueryGuard Guard = new();

    public DbSet<Payee> Payees => Set<Payee>();

    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Payee>(payee =>
        {
            payee.RecordChangesAs("test.payees.payees");
            payee.Property(p => p.Id).ValueGeneratedNever();
            payee.Property(p => p.Name).HasMaxLength(50);
            payee.Property(p => p.Pan).HasMaxLength(10).IsProtected(PanPurpose);
            payee.HasMany(p => p.Payments).WithOne(p => p.Payee).HasForeignKey(p => p.PayeeId);
        });
        modelBuilder.Entity<Payment>();
        base.OnModelCreating(modelBuilder);
    }

    private static DbContextOptions<PayeeContext> Options() =>
        new DbContextOptionsBuilder<PayeeContext>().UseSqlServer().AddInterceptors(Guard).Options;

    internal interface IIdentified
    {
        string? Pan { get; }
    }

    internal sealed class Payee : IAuditable, IIdentified
    {
        public Guid Id { get; set; } = Guid.CreateVersion7();

        public string Name { get; set; } = string.Empty;

        public string? Pan { get; set; }

        public List<Payment> Payments { get; } = [];

        public DateTimeOffset CreatedAt { get; set; }

        public Guid CreatedBy { get; set; }

        public DateTimeOffset? ModifiedAt { get; set; }

        public Guid? ModifiedBy { get; set; }
    }

    internal sealed class Payment
    {
        public Guid Id { get; set; }

        public Guid PayeeId { get; set; }

        public Payee Payee { get; set; } = null!;

        public int Amount { get; set; }
    }
}

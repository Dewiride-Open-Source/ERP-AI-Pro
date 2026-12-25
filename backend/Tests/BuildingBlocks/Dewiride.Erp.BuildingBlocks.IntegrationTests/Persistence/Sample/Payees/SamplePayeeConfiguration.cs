using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.BuildingBlocks.Persistence.Protection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Persistence.Sample.Payees;

public sealed class SamplePayeeConfiguration : IEntityTypeConfiguration<SamplePayee>
{
    public const string ChangeKey = "test.sample.payees";

    public const string PanPurpose = "test.sample.payees.pan";

    public const string AccountNumberPurpose = "test.sample.payees.account-number";

    public void Configure(EntityTypeBuilder<SamplePayee> builder)
    {
        builder.ToTable("SamplePayees");
        builder.RecordChangesAs(ChangeKey);
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Name).HasMaxLength(SamplePayee.NameMaxLength);
        builder.Property(p => p.Pan).HasMaxLength(SamplePayee.PanMaxLength).IsFixedLength().IsUnicode(false).IsProtected(PanPurpose);
        builder.Property(p => p.AccountNumber).HasMaxLength(SamplePayee.AccountNumberMaxLength).IsProtected(AccountNumberPurpose);
    }
}

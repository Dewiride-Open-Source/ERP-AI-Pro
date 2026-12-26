using Dewiride.Erp.BuildingBlocks.Kernel.Taxation;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Persistence;

internal sealed class GstRegistrationConfiguration : IEntityTypeConfiguration<GstRegistration>
{
    public void Configure(EntityTypeBuilder<GstRegistration> builder)
    {
        builder.ToTable("GstRegistrations");
        builder.RecordChangesAs("finance.core.gst-registrations");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Gstin).HasMaxLength(Gstins.Length).IsFixedLength().IsUnicode(false);
    }
}

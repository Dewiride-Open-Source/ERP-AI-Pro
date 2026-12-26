using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Rates;
using Dewiride.Erp.Modules.Identity.Users.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Persistence;

internal sealed class EngagementRateConfiguration : IEntityTypeConfiguration<EngagementRate>
{
    public void Configure(EntityTypeBuilder<EngagementRate> builder)
    {
        builder.ToTable("EngagementRates");
        builder.RecordChangesAs("clients.core.engagement-rates");
        builder.FileChangesUnder(r => r.EngagementId);
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.DesignationId).ReferencesRecordsOf(UsersRecordTypes.Designations);
        builder.Property(r => r.Unit).HasConversion<byte>();
        builder.HasIndex(r => new { r.EngagementId, r.DesignationId, r.EffectiveFrom }).IsUnique();
    }
}

using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Milestones;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Persistence;

internal sealed class EngagementMilestoneConfiguration : IEntityTypeConfiguration<EngagementMilestone>
{
    public void Configure(EntityTypeBuilder<EngagementMilestone> builder)
    {
        builder.ToTable("EngagementMilestones");
        builder.RecordChangesAs("clients.core.engagement-milestones");
        builder.FileChangesUnder(m => m.EngagementId);
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.Name).HasMaxLength(EngagementTerms.NameMaxLength);
        builder.HasIndex(m => m.EngagementId);
    }
}

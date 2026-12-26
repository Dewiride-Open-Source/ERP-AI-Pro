using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain;
using Dewiride.Erp.Modules.Identity.Users.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Persistence;

// The contract is a record of its own in the history, not filed under its client, because its rates, its milestones and its files are
// filed under it and a change has one subject. The index over the last day serves the reminders, which look at contracts that end.
internal sealed class EngagementConfiguration : IEntityTypeConfiguration<Engagement>
{
    public void Configure(EntityTypeBuilder<Engagement> builder)
    {
        builder.ToTable("Engagements");
        builder.RecordChangesAs("clients.core.engagements");
        builder.HasKey(e => e.Id);
        builder.HasOne<Client>().WithMany().HasForeignKey(e => e.ClientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(e => e.Rates).WithOne().HasForeignKey(r => r.EngagementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(e => e.Milestones).WithOne().HasForeignKey(m => m.EngagementId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(e => e.Name).HasMaxLength(EngagementTerms.NameMaxLength);
        builder.Property(e => e.Billing).HasConversion<byte>();
        builder.Property(e => e.OrderNumber).HasMaxLength(EngagementTerms.OrderNumberMaxLength);
        builder.Property(e => e.ResponsibleId).ReferencesRecordsOf(UsersRecordTypes.People);
        builder.HasIndex(e => e.ClientId);
        builder.HasIndex(e => e.EndsOn).HasFilter("[EndsOn] IS NOT NULL AND [ReminderDays] IS NOT NULL AND [IsDeleted] = 0");
    }
}

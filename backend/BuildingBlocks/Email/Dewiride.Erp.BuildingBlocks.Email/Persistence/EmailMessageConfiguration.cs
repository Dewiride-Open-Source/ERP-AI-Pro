using Dewiride.Erp.BuildingBlocks.Attachments.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Jobs.Domain;
using Dewiride.Erp.BuildingBlocks.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dewiride.Erp.BuildingBlocks.Email.Persistence;

// Every context of a module that sends emails maps this table, so an email commits with the change it tells about; the table
// belongs to EmailDbContext, so the mapping leaves it out of every other context's migrations. A module that uses nothing of the
// attachments or the jobs has a context that does not convert their ids, so the mapping does. The filtered index holds the emails
// not yet sent, which are few, for the relay.
internal sealed class EmailMessageConfiguration : IEntityTypeConfiguration<EmailMessage>
{
    public const string UnsentIndexName = "IX_EmailMessages_Unsent";

    public void Configure(EntityTypeBuilder<EmailMessage> builder)
    {
        builder.ToTable(EmailTables.Messages, EmailTables.Schema, table => table.ExcludeFromMigrations());
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.Kind).HasMaxLength(EmailKinds.MaxLength).IsUnicode(false);
        builder.Property(m => m.Key).HasMaxLength(EmailKeys.MaxLength).IsUnicode(false);
        builder.ComplexCollection(m => m.Recipients, recipients => recipients.ToJson());
        builder.Property(m => m.Subject).HasMaxLength(EmailMessage.SubjectMaxLength);
        builder.PrimitiveCollection(m => m.Attachments).ElementType().HasConversion<StronglyTypedIdConverter<AttachmentId>>();
        builder.Property(m => m.RunId).HasConversion<StronglyTypedIdConverter<JobRunId>>();
        builder.HasIndex(m => new { m.Kind, m.Key }).IsUnique();
        builder.HasIndex(m => new { m.QueuedAt, m.Id });
        builder.HasIndex(m => new { m.QueuedAt, m.Id }, UnsentIndexName).HasFilter("[SentAt] IS NULL").IncludeProperties(m => m.RunId);
    }
}

using Dewiride.Erp.BuildingBlocks.Attachments.Domain;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dewiride.Erp.BuildingBlocks.Attachments.Persistence;

internal sealed class AttachmentConfiguration : IEntityTypeConfiguration<Attachment>
{
    public void Configure(EntityTypeBuilder<Attachment> builder)
    {
        builder.ToTable("Attachments");
        builder.RecordChangesAs("platform.attachments.files");
        builder.FileChangesUnder(a => a.RecordType, a => a.RecordId);
        builder.HasKey(a => a.Id);
        builder.Property(a => a.FileName).HasMaxLength(Attachment.FileNameMaxLength);
        builder.Property(a => a.ContentType).HasMaxLength(Attachment.ContentTypeMaxLength).IsUnicode(false);
        builder.Property(a => a.ScanStatus).HasConversion<byte>();
        builder.Property(a => a.RecordType).HasMaxLength(ChangeRecordMapping.KeyMaxLength).IsUnicode(false).ExcludeFromChangeRecords();
        builder.Property(a => a.RecordId).ExcludeFromChangeRecords();
        builder.Ignore(a => a.Record);
        builder.HasOne(a => a.Content).WithMany().HasForeignKey(a => a.ContentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(a => a.CreatedAt);
        builder.HasIndex(a => new { a.RecordId, a.CreatedAt }).HasFilter("[RecordId] IS NOT NULL");
    }
}

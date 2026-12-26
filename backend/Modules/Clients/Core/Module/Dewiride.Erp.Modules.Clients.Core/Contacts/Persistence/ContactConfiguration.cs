using Dewiride.Erp.BuildingBlocks.Kernel.Contact;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dewiride.Erp.Modules.Clients.Core.Contacts.Persistence;

// A deleted contact keeps its row, so the unique index leaves deleted rows out and the email of a contact deleted by mistake
// can be recorded again. A contact's changes are filed under its client, whose history shows whom the company turned to.
internal sealed class ContactConfiguration : IEntityTypeConfiguration<Contact>
{
    public void Configure(EntityTypeBuilder<Contact> builder)
    {
        builder.ToTable("Contacts");
        builder.RecordChangesAs("clients.core.contacts");
        builder.FileChangesUnder(c => c.ClientId);
        builder.HasKey(c => c.Id);
        builder.HasOne<Client>().WithMany().HasForeignKey(c => c.ClientId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(c => c.Name).HasMaxLength(ContactProfile.NameMaxLength);
        builder.Property(c => c.JobTitle).HasMaxLength(ContactProfile.JobTitleMaxLength);
        builder.PrimitiveCollection(c => c.ContactFor).ElementType().HasConversion<string>();
        builder.Property(c => c.WorkEmail).HasMaxLength(EmailAddresses.MaxLength);
        builder.Property(c => c.PhoneNumber).HasMaxLength(PhoneNumbers.MaxLength).IsUnicode(false);
        builder.HasIndex(c => new { c.ClientId, c.WorkEmail }).IsUnique().HasFilter("[WorkEmail] IS NOT NULL AND [IsDeleted] = 0");
        builder.HasIndex(c => new { c.ClientId, c.Name });
    }
}

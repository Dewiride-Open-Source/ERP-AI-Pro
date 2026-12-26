using Dewiride.Erp.BuildingBlocks.Kernel.Contact;
using Dewiride.Erp.BuildingBlocks.Kernel.Taxation;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Persistence;

// A deleted client keeps its row, so the unique index leaves deleted rows out and the GSTIN of a client deleted by mistake can
// be recorded again.
internal sealed class ClientConfiguration : IEntityTypeConfiguration<Client>
{
    public void Configure(EntityTypeBuilder<Client> builder)
    {
        builder.ToTable("Clients");
        builder.RecordChangesAs("clients.core.clients");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Kind).HasConversion<byte>();
        builder.Property(c => c.Gstin).HasMaxLength(Gstins.Length).IsFixedLength().IsUnicode(false);
        builder.Property(c => c.LegalName).HasMaxLength(ClientProfile.NameMaxLength);
        builder.Property(c => c.TradeName).HasMaxLength(ClientProfile.NameMaxLength);
        builder.Property(c => c.AddressLine1).HasMaxLength(ClientProfile.AddressLineMaxLength);
        builder.Property(c => c.AddressLine2).HasMaxLength(ClientProfile.AddressLineMaxLength);
        builder.Property(c => c.City).HasMaxLength(ClientProfile.CityMaxLength);
        builder.Property(c => c.StateCode).HasMaxLength(Gstins.StateCodeLength).IsFixedLength().IsUnicode(false);
        builder.Property(c => c.PostalCode).HasMaxLength(ClientProfile.PostalCodeMaxLength).IsUnicode(false);
        builder.Property(c => c.CountryCode).HasMaxLength(ClientProfile.CountryCodeLength).IsFixedLength().IsUnicode(false);
        builder.Property(c => c.InvoiceEmail).HasMaxLength(EmailAddresses.MaxLength);
        builder.Property(c => c.PhoneNumber).HasMaxLength(PhoneNumbers.MaxLength).IsUnicode(false);
        builder.Property(c => c.Tan).HasMaxLength(Tans.Length).IsFixedLength().IsUnicode(false);
        builder.Property(c => c.TaxDeduction).HasConversion<byte>();
        builder.Property(c => c.Status).HasConversion<byte>();
        builder.HasIndex(c => c.Gstin).IsUnique().HasFilter("[Gstin] IS NOT NULL AND [IsDeleted] = 0");
        builder.HasIndex(c => c.LegalName);
    }
}

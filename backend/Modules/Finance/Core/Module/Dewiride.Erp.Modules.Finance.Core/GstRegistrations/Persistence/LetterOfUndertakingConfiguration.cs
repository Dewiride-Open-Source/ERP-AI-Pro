using System.Globalization;
using Dewiride.Erp.BuildingBlocks.Kernel.Time;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Persistence;

// The year is stored as its label, so the audit trail shows 2026-27.
internal sealed class LetterOfUndertakingConfiguration : IEntityTypeConfiguration<LetterOfUndertaking>
{
    private const int YearLength = 7;

    public void Configure(EntityTypeBuilder<LetterOfUndertaking> builder)
    {
        builder.ToTable("LettersOfUndertaking");
        builder.RecordChangesAs("finance.core.letters-of-undertaking");
        builder.FileChangesUnder(l => l.RegistrationId);
        builder.HasKey(l => l.Id);
        builder.Property(l => l.FinancialYear)
            .HasConversion(year => year.Label, label => FinancialYear.Parse(label, CultureInfo.InvariantCulture))
            .HasMaxLength(YearLength)
            .IsFixedLength()
            .IsUnicode(false);
        builder.Property(l => l.Number).HasMaxLength(LetterOfUndertaking.NumberMaxLength).IsUnicode(false);
        builder.HasOne<GstRegistration>().WithMany().HasForeignKey(l => l.RegistrationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(l => new { l.RegistrationId, l.FinancialYear }).IsUnique();
    }
}

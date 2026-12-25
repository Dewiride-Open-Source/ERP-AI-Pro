using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Persistence;

internal sealed class NoteConfiguration : IEntityTypeConfiguration<Note>
{
    public void Configure(EntityTypeBuilder<Note> builder)
    {
        builder.ToTable("Notes");
        builder.RecordChangesAs("samples.notebook.notes");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Name).HasMaxLength(Note.NameMaxLength);
        builder.HasIndex(e => e.Name);
    }
}

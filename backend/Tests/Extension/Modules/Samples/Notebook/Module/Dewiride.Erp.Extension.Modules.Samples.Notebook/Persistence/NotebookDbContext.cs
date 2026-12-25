using Dewiride.Erp.BuildingBlocks.Persistence;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Domain;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.Persistence;

internal sealed class NotebookDbContext(DbContextOptions<NotebookDbContext> options) : ModuleDbContext(options, SchemaName)
{
    public const string SchemaName = "samples_notebook";

    public DbSet<Note> Notes => Set<Note>();
}

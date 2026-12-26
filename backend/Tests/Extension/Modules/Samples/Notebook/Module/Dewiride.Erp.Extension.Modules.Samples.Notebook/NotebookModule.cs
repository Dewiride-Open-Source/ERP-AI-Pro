using Dewiride.Erp.BuildingBlocks.Application.DependencyInjection;
using Dewiride.Erp.BuildingBlocks.Approvals.Definitions;
using Dewiride.Erp.BuildingBlocks.Modules;
using Dewiride.Erp.BuildingBlocks.Persistence;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.BuildingBlocks.Persistence.Migrations;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Contracts;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Integration;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Endpoints;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Persistence;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Persistence;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook;

public sealed class NotebookModule : IModule
{
    public const string FeatureFlag = "Erp.Modules.Samples.Notebook";

    public ModuleDescriptor Descriptor { get; } = new(
        Domain: "Samples",
        Name: "Notebook",
        Schema: NotebookDbContext.SchemaName,
        RoutePrefix: "/samples/notebook",
        FeatureFlag: FeatureFlag,
        Permissions:
        [
            new(NotebookPermissions.ReadNotes, [], "Read the notes of everyone."),
            new(NotebookPermissions.CreateNotes, [], "Write a note."),
        ],
        Capabilities: []);

    public void AddServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.AddModuleDbContext<NotebookDbContext>(NotebookDbContext.SchemaName);
        builder.Services.AddCodeMigration<TidyNoteNames>(TidyNoteNames.Id, NotebookDbContext.SchemaName);
        builder.Services.AddHandlersFromAssembly(typeof(NotebookModule).Assembly);
        builder.Services.TryAddEnumerable(ServiceDescriptor.Scoped<IRecordNames, NoteRecordNames>());
        builder.Services.ReplaceApprovalRouting<HumanResourcesRouting>();
        builder.Services.AddValidation();
    }

    public void MapEndpoints(RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        NoteEndpoints.Map(group);
    }
}

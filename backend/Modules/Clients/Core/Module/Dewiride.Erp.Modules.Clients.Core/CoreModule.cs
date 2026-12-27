using Dewiride.Erp.BuildingBlocks.Application.DependencyInjection;
using Dewiride.Erp.BuildingBlocks.Attachments.Records;
using Dewiride.Erp.BuildingBlocks.Jobs.Definitions;
using Dewiride.Erp.BuildingBlocks.Kernel.Access;
using Dewiride.Erp.BuildingBlocks.Modules;
using Dewiride.Erp.BuildingBlocks.Persistence;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.Modules.Clients.Core.Clients.Application;
using Dewiride.Erp.Modules.Clients.Core.Clients.Application.Imports;
using Dewiride.Erp.Modules.Clients.Core.Clients.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Application;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.Contracts;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Application;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Application.Reminding;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Hosting;
using Dewiride.Erp.Modules.Clients.Core.Integration;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Dewiride.Erp.Modules.Clients.Core.PublicApi;
using Dewiride.Erp.Modules.Clients.Core.Taxes.Application;
using Dewiride.Erp.Modules.Clients.Core.Taxes.Endpoints;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Dewiride.Erp.Modules.Clients.Core;

public sealed class CoreModule : IModule
{
    public const string FeatureFlag = "Erp.Modules.Clients.Core";

    public ModuleDescriptor Descriptor { get; } = new(
        Domain: "Clients",
        Name: "Core",
        Schema: CoreDbContext.SchemaName,
        RoutePrefix: "/clients/core",
        FeatureFlag: FeatureFlag,
        Permissions:
        [
            new(CorePermissions.ReadClients, [ErpRole.Finance, ErpRole.Manager], "See the company's clients with their GST numbers, addresses, contacts, payment terms and taxes, and the contracts with them, prices included."),
            new(CorePermissions.CreateClients, [ErpRole.Finance], "Add clients."),
            new(CorePermissions.ChangeClients, [ErpRole.Finance], "Change a client's details, taxes, contacts and contracts, make a client inactive or active again, and delete one added by mistake."),
        ],
        Capabilities: []);

    public void AddServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.AddModuleDbContext<CoreDbContext>(CoreDbContext.SchemaName);
        builder.Services.AddHandlersFromAssembly(typeof(CoreModule).Assembly);
        builder.Services.AddScoped<ClientProfiles>();
        builder.Services.AddScoped<ClientImports>();
        builder.Services.AddScoped<ContactProfiles>();
        builder.Services.AddScoped<EngagementTermsCheck>();
        builder.Services.AddScoped<EngagementReminders>();
        builder.Services.AddScoped<StatutoryDeductions>();
        builder.Services.AddScoped<IClientTaxes, ClientTaxDirectory>();
        builder.Services.TryAddEnumerable(ServiceDescriptor.Scoped<IRecordNames, ClientRecordNames>());
        builder.Services.TryAddEnumerable(ServiceDescriptor.Scoped<IRecordNames, EngagementRecordNames>());
        builder.Services.TryAddEnumerable(ServiceDescriptor.Scoped<IRecordFiles, EngagementFiles>());
        builder.Services.AddOptions<EngagementReminderOptions>().BindConfiguration(EngagementReminderOptions.SectionName);
        builder.Services.AddRecurringJob<EngagementReminderJob, EngagementReminderOptions>(EngagementReminderJob.Definition, options => options.EngagementReminderSchedule);
        builder.Services.AddValidation();
    }

    public void MapEndpoints(RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        ClientEndpoints.Map(group);
        ClientImportEndpoints.Map(group);
        ContactEndpoints.Map(group);
        EngagementEndpoints.Map(group);
        TaxEndpoints.Map(group);
    }
}

using Dewiride.Erp.BuildingBlocks.Application.DependencyInjection;
using Dewiride.Erp.BuildingBlocks.Kernel.Access;
using Dewiride.Erp.BuildingBlocks.Modules;
using Dewiride.Erp.BuildingBlocks.Persistence;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.Modules.Finance.Core.Contracts;
using Dewiride.Erp.Modules.Finance.Core.Contracts.GstRegistrations;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Endpoints;
using Dewiride.Erp.Modules.Finance.Core.Integration;
using Dewiride.Erp.Modules.Finance.Core.Persistence;
using Dewiride.Erp.Modules.Finance.Core.PublicApi;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Dewiride.Erp.Modules.Finance.Core;

public sealed class CoreModule : IModule
{
    public const string FeatureFlag = "Erp.Modules.Finance.Core";

    public ModuleDescriptor Descriptor { get; } = new(
        Domain: "Finance",
        Name: "Core",
        Schema: CoreDbContext.SchemaName,
        RoutePrefix: "/finance/core",
        FeatureFlag: FeatureFlag,
        Permissions:
        [
            new(CorePermissions.ReadGstRegistration, [ErpRole.Finance, ErpRole.Manager], "See the company's own GST number and its letters of undertaking (LUT)."),
            new(CorePermissions.ChangeGstRegistration, [ErpRole.Finance], "Enter and change the company's own GST number and its letters of undertaking (LUT)."),
        ],
        Capabilities: []);

    public void AddServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.AddModuleDbContext<CoreDbContext>(CoreDbContext.SchemaName);
        builder.Services.AddHandlersFromAssembly(typeof(CoreModule).Assembly);
        builder.Services.AddScoped<ICompanyGst, CompanyGstDirectory>();
        builder.Services.TryAddEnumerable(ServiceDescriptor.Scoped<IRecordNames, GstRegistrationRecordNames>());
        builder.Services.AddValidation();
    }

    public void MapEndpoints(RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        GstRegistrationEndpoints.Map(group);
    }
}

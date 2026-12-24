using Dewiride.Erp.BuildingBlocks.Application.DependencyInjection;
using Dewiride.Erp.BuildingBlocks.Modules;
using Dewiride.Erp.Modules.Platform.Email.Contracts;
using Dewiride.Erp.Modules.Platform.Email.Messages.Endpoints;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Dewiride.Erp.Modules.Platform.Email;

public sealed class EmailModule : IModule
{
    public const string FeatureFlag = "Erp.Modules.Platform.Email";

    public ModuleDescriptor Descriptor { get; } = new(
        Domain: "Platform",
        Name: "Email",
        Schema: null,
        RoutePrefix: "/platform/email",
        FeatureFlag: FeatureFlag,
        Permissions:
        [
            new(EmailPermissions.Read, [], "See every email the ERP has sent or is about to send: who it goes to, its subject, and why it could not be sent."),
            new(EmailPermissions.Send, [], "Send yourself a test email, and send again an email that could not be sent."),
        ],
        Capabilities: []);

    public void AddServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddHandlersFromAssembly(typeof(EmailModule).Assembly);
        builder.Services.AddValidation();
    }

    public void MapEndpoints(RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        MessageEndpoints.Map(group);
    }
}

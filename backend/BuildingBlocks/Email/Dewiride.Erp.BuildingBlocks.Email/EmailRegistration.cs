using Dewiride.Erp.BuildingBlocks.Email.Delivery;
using Dewiride.Erp.BuildingBlocks.Email.Hosting;
using Dewiride.Erp.BuildingBlocks.Email.Log;
using Dewiride.Erp.BuildingBlocks.Email.Options;
using Dewiride.Erp.BuildingBlocks.Email.Persistence;
using Dewiride.Erp.BuildingBlocks.Email.Queueing;
using Dewiride.Erp.BuildingBlocks.Email.Retention;
using Dewiride.Erp.BuildingBlocks.Email.Sending;
using Dewiride.Erp.BuildingBlocks.Email.Template;
using Dewiride.Erp.BuildingBlocks.Jobs.Definitions;
using Dewiride.Erp.BuildingBlocks.Persistence;
using Dewiride.Erp.BuildingBlocks.Persistence.Retention;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Dewiride.Erp.BuildingBlocks.Email;

// The transport that sends through Microsoft Graph needs the API's own sign-in to Entra, so the authentication building block
// registers it, in the API alone.
public static class EmailRegistration
{
    public static IHostApplicationBuilder AddErpEmail(this IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddOptions<WebOriginOptions>().BindConfiguration(WebOriginOptions.SectionName);
        // No ValidateOnStart: EmailSettingsCheck validates when the API starts, and the migrator, which composes these services
        // without starting its host, sends no email.
        builder.Services.AddOptions<EmailOptions>().BindConfiguration(EmailOptions.SectionName);
        builder.Services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<EmailOptions>, EmailOptionsValidator>());
        builder.AddModuleDbContext<EmailDbContext>(EmailDbContext.SchemaName);
        builder.Services.TryAddSingleton(_ => EmailFolder.OfThisComputer());
        builder.Services.TryAddSingleton<EmailTemplate>();
        builder.Services.TryAddEnumerable(ServiceDescriptor.Singleton<IEmailTransport, FolderEmailTransport>());
        builder.Services.TryAddScoped<IEmails, EmailQueue>();
        builder.Services.TryAddScoped<IEmailLog, EmailLog>();
        builder.Services.AddJob<SendEmailJob, EmailToSend>(SendEmailJob.Definition);
        builder.Services.AddJobRunSource<EmailRelay>();
        builder.Services.AddRetentionSweep<EmailRetentionSweep>();
        builder.Services.AddHostedService<EmailSettingsCheck>();

        return builder;
    }
}

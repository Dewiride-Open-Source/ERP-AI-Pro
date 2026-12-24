using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Dewiride.Erp.BuildingBlocks.Email.Hosting;

// Reads the email settings when the API starts, so a wrong one stops the start instead of the first email.
internal sealed partial class EmailSettingsCheck(IOptions<EmailOptions> options, ILogger<EmailSettingsCheck> logger) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        var delivery = options.Value.Delivery;
        if (delivery == EmailDelivery.None)
        {
            LogNotSetUp();
        }
        else
        {
            LogReady(delivery);
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(Level = LogLevel.Information, Message = "Emails are delivered by {Delivery}")]
    private partial void LogReady(EmailDelivery delivery);

    [LoggerMessage(Level = LogLevel.Information, Message = "Emails are not set up, so the ERP sends none")]
    private partial void LogNotSetUp();
}

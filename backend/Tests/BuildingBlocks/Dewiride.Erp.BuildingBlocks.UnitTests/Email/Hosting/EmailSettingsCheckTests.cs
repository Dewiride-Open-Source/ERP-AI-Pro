using Dewiride.Erp.BuildingBlocks.Email;
using Dewiride.Erp.BuildingBlocks.Email.Hosting;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Email.Hosting;

public sealed class EmailSettingsCheckTests
{
    private readonly FakeLogger<EmailSettingsCheck> _logger = new();

    [Theory]
    [InlineData(EmailDelivery.None, "Emails are not set up, so the ERP sends none")]
    [InlineData(EmailDelivery.Folder, "Emails are delivered by Folder")]
    [InlineData(EmailDelivery.Microsoft365, "Emails are delivered by Microsoft365")]
    public async Task StartAsync_ValidSettings_SaysHowEmailsAreDelivered(EmailDelivery delivery, string expected)
    {
        var check = new EmailSettingsCheck(Microsoft.Extensions.Options.Options.Create(new EmailOptions { Delivery = delivery }), _logger);

        await check.StartAsync(TestContext.Current.CancellationToken);
        await check.StopAsync(TestContext.Current.CancellationToken);

        Assert.Equal(expected, Assert.Single(_logger.Collector.GetSnapshot()).Message);
    }

    [Fact]
    public async Task StartAsync_InvalidSettings_StopsTheStart()
    {
        var check = new EmailSettingsCheck(new InvalidOptions(), _logger);

        await Assert.ThrowsAsync<OptionsValidationException>(() => check.StartAsync(TestContext.Current.CancellationToken));
    }

    private sealed class InvalidOptions : IOptions<EmailOptions>
    {
        public EmailOptions Value => throw new OptionsValidationException(string.Empty, typeof(EmailOptions), ["The settings are wrong."]);
    }
}

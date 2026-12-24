using Dewiride.Erp.BuildingBlocks.Email;
using Dewiride.Erp.Testing;
using Microsoft.Extensions.Options;

namespace Dewiride.Erp.Host.Api.IntegrationTests.Configuration;

public sealed class EmailSettingsStartupTests
{
    [Theory]
    [InlineData(ErpApiFactory.EmailSenderAddressKey, "", "must be the address of the mailbox the ERP sends from")]
    [InlineData(ErpApiFactory.EmailSenderAddressKey, "Example ERP", "must be the address of the mailbox the ERP sends from")]
    [InlineData(ErpApiFactory.EmailSenderNameKey, "", "must be the name people see as the sender")]
    public void Start_WithAMissingOrInvalidSender_FailsNamingTheSetting(string key, string value, string rule)
    {
        using var factory = new ErpApiFactory().WithConfiguration(key, value);

        var failure = Assert.IsType<OptionsValidationException>(factory.StartFailure());

        Assert.Equal(typeof(EmailOptions), failure.OptionsType);
        Assert.Contains($"{key} {rule}", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Start_WithTheFolderDeliveryInProduction_FailsNamingTheSetting()
    {
        using var factory = ErpApiFactory.ForEnvironment(Environments.Production).WithConfiguration(ErpApiFactory.EmailDeliveryKey, nameof(EmailDelivery.Folder));

        var failure = Assert.IsType<OptionsValidationException>(factory.StartFailure());

        Assert.Equal(typeof(EmailOptions), failure.OptionsType);
        Assert.Contains($"{ErpApiFactory.EmailDeliveryKey} must not be folder in Production", failure.Message, StringComparison.Ordinal);
    }
}

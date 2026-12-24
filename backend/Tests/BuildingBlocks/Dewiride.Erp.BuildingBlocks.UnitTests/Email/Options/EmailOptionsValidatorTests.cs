using Dewiride.Erp.BuildingBlocks.Email;
using Dewiride.Erp.BuildingBlocks.Email.Options;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Email.Options;

public sealed class EmailOptionsValidatorTests
{
    private const string Section = EmailOptions.SectionName;

    [Fact]
    public void Validate_NoDelivery_NeedsNothingElse()
    {
        var result = Validate(new EmailOptions(), Environments.Production, webOrigin: null);

        Assert.True(result.Succeeded, result.FailureMessage);
    }

    [Theory]
    [InlineData(EmailDelivery.Folder, "Development")]
    [InlineData(EmailDelivery.Folder, "Testing")]
    [InlineData(EmailDelivery.Microsoft365, "Development")]
    [InlineData(EmailDelivery.Microsoft365, "Production")]
    public void Validate_SenderAndWebOriginGiven_Succeeds(EmailDelivery delivery, string environment)
    {
        var result = Validate(ValidOptions(delivery), environment);

        Assert.True(result.Succeeded, result.FailureMessage);
    }

    [Fact]
    public void Validate_FolderInProduction_Fails()
    {
        var result = Validate(ValidOptions(EmailDelivery.Folder), Environments.Production);

        Assert.True(result.Failed);
        Assert.Contains($"{Section}:Delivery must not be folder in Production", result.FailureMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_UnknownDelivery_Fails()
    {
        var result = Validate(ValidOptions((EmailDelivery)7), Environments.Development);

        Assert.True(result.Failed);
        Assert.Contains($"{Section}:Delivery must be none, folder or microsoft365", result.FailureMessage, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("erp")]
    [InlineData("Dewiride ERP <erp@example.com>")]
    public void Validate_SenderAddressNotAnAddress_Fails(string? address)
    {
        var options = ValidOptions(EmailDelivery.Microsoft365);
        options.SenderAddress = address;

        var result = Validate(options, Environments.Production);

        Assert.True(result.Failed);
        Assert.Contains($"{Section}:SenderAddress must be the address of the mailbox", result.FailureMessage, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    [InlineData("Test\nERP")]
    public void Validate_SenderNameNotOneLine_Fails(string? name)
    {
        var options = ValidOptions(EmailDelivery.Microsoft365);
        options.SenderName = name;

        var result = Validate(options, Environments.Production);

        Assert.True(result.Failed);
        Assert.Contains($"{Section}:SenderName must be the name people see", result.FailureMessage, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(EmailOptions.SenderNameMaxLength, true)]
    [InlineData(EmailOptions.SenderNameMaxLength + 1, false)]
    public void Validate_LongSenderName_IsJudgedByItsLength(int length, bool expected)
    {
        var options = ValidOptions(EmailDelivery.Microsoft365);
        options.SenderName = new string('E', length);

        Assert.Equal(expected, Validate(options, Environments.Production).Succeeded);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public void Validate_NoWebOrigin_Fails(string? webOrigin)
    {
        var result = Validate(ValidOptions(EmailDelivery.Folder), Environments.Development, webOrigin);

        Assert.True(result.Failed);
        Assert.Contains("Erp:Platform:Identity:WebOrigin is required", result.FailureMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_SeveralMistakes_NamesThemAll()
    {
        var result = Validate(new EmailOptions { Delivery = EmailDelivery.Folder }, Environments.Production, webOrigin: null);

        Assert.True(result.Failed);
        Assert.Equal(4, result.Failures.Count());
    }

    private static Microsoft.Extensions.Options.ValidateOptionsResult Validate(EmailOptions options, string environment, string? webOrigin = "https://erp.example.com") =>
        new EmailOptionsValidator(new TestEnvironment(environment), Microsoft.Extensions.Options.Options.Create(new WebOriginOptions { WebOrigin = webOrigin })).Validate(null, options);

    private static EmailOptions ValidOptions(EmailDelivery delivery) => new() { Delivery = delivery, SenderAddress = "erp@example.com", SenderName = "Test ERP" };

    private sealed class TestEnvironment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;

        public string ApplicationName { get; set; } = "Tests";

        public string ContentRootPath { get; set; } = string.Empty;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}

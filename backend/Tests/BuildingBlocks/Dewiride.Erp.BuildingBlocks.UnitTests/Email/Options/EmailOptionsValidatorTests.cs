using Dewiride.Erp.BuildingBlocks.Email;
using Dewiride.Erp.BuildingBlocks.Email.Options;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Email.Options;

public sealed class EmailOptionsValidatorTests
{
    private const string Section = EmailOptions.SectionName;

    [Fact]
    public void Validate_NoDelivery_NeedsNothingElse()
    {
        var result = Validate(new EmailOptions(), webOrigin: null);

        Assert.True(result.Succeeded, result.FailureMessage);
    }

    [Fact]
    public void Validate_SenderAndWebOriginGiven_Succeeds()
    {
        var result = Validate(ValidOptions());

        Assert.True(result.Succeeded, result.FailureMessage);
    }

    [Fact]
    public void Validate_UnknownDelivery_Fails()
    {
        var options = ValidOptions();
        options.Delivery = (EmailDelivery)7;

        var result = Validate(options);

        Assert.True(result.Failed);
        Assert.Contains($"{Section}:Delivery must be none or microsoft365", result.FailureMessage, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("erp")]
    [InlineData("Dewiride ERP <erp@example.com>")]
    public void Validate_SenderAddressNotAnAddress_Fails(string? address)
    {
        var options = ValidOptions();
        options.SenderAddress = address;

        var result = Validate(options);

        Assert.True(result.Failed);
        Assert.Contains($"{Section}:SenderAddress must be the address of the mailbox", result.FailureMessage, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    [InlineData("Test\nERP")]
    public void Validate_SenderNameNotOneLine_Fails(string? name)
    {
        var options = ValidOptions();
        options.SenderName = name;

        var result = Validate(options);

        Assert.True(result.Failed);
        Assert.Contains($"{Section}:SenderName must be the name people see", result.FailureMessage, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(EmailOptions.SenderNameMaxLength, true)]
    [InlineData(EmailOptions.SenderNameMaxLength + 1, false)]
    public void Validate_LongSenderName_IsJudgedByItsLength(int length, bool expected)
    {
        var options = ValidOptions();
        options.SenderName = new string('E', length);

        Assert.Equal(expected, Validate(options).Succeeded);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public void Validate_NoWebOrigin_Fails(string? webOrigin)
    {
        var result = Validate(ValidOptions(), webOrigin);

        Assert.True(result.Failed);
        Assert.Contains("Erp:Platform:Identity:WebOrigin is required", result.FailureMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_SeveralMistakes_NamesThemAll()
    {
        var result = Validate(new EmailOptions { Delivery = EmailDelivery.Microsoft365 }, webOrigin: null);

        Assert.True(result.Failed);
        Assert.Equal(3, result.Failures.Count());
    }

    private static Microsoft.Extensions.Options.ValidateOptionsResult Validate(EmailOptions options, string? webOrigin = "https://erp.example.com") =>
        new EmailOptionsValidator(Microsoft.Extensions.Options.Options.Create(new WebOriginOptions { WebOrigin = webOrigin })).Validate(null, options);

    private static EmailOptions ValidOptions() => new() { Delivery = EmailDelivery.Microsoft365, SenderAddress = "erp@example.com", SenderName = "Test ERP" };
}

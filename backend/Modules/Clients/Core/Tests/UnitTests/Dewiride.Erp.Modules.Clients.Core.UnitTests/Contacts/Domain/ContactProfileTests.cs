using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Domain;

namespace Dewiride.Erp.Modules.Clients.Core.UnitTests.Contacts.Domain;

public sealed class ContactProfileTests
{
    [Fact]
    public void From_CompleteContact_KeepsEveryValueInOneForm()
    {
        var entry = ContactEntries.Complete with { Name = "  Priya\r\n Nair ", JobTitle = "Head\tof  Finance", WorkEmail = " priya.nair@example.com " };

        var profile = ContactProfile.From(entry).Value;

        Assert.Equal("Priya Nair", profile.Name);
        Assert.Equal("Head of Finance", profile.JobTitle);
        Assert.Equal("priya.nair@example.com", profile.WorkEmail);
        Assert.Equal("+919876543210", profile.PhoneNumber);
        Assert.Equal([ContactTopic.Invoices, ContactTopic.Agreements], profile.ContactFor);
    }

    [Fact]
    public void From_BlankJobTitle_HasNone()
    {
        Assert.Null(ContactProfile.From(ContactEntries.Complete with { JobTitle = " \t" }).Value.JobTitle);
    }

    [Fact]
    public void From_ReasonsInAnyOrderAndTwice_KeepsEachOnceInTheOrderOfTheList()
    {
        var entry = ContactEntries.Complete with { ContactFor = [ContactTopic.Agreements, ContactTopic.Work, ContactTopic.Invoices, ContactTopic.Work] };

        Assert.Equal([ContactTopic.Invoices, ContactTopic.Work, ContactTopic.Agreements], ContactProfile.From(entry).Value.ContactFor);
    }

    [Fact]
    public void From_NoReason_IsAGeneralContact()
    {
        Assert.Empty(ContactProfile.From(ContactEntries.Complete with { ContactFor = [] }).Value.ContactFor);
    }

    [Theory]
    [InlineData("priya.nair@example.com", null, "priya.nair@example.com", null)]
    [InlineData(null, "020 2612 3456", null, "+912026123456")]
    [InlineData(" ", "+1 206 555 0100", null, "+12065550100")]
    public void From_ContactWithAnEmailOrAPhoneNumber_NeedsOnlyOneOfThem(string? workEmail, string? phoneNumber, string? keptEmail, string? keptNumber)
    {
        var profile = ContactProfile.From(ContactEntries.Complete with { WorkEmail = workEmail, PhoneNumber = phoneNumber }).Value;

        Assert.Equal((keptEmail, keptNumber), (profile.WorkEmail, profile.PhoneNumber));
    }

    [Fact]
    public void From_TextOfTheMostCharacters_IsKeptWhole()
    {
        var entry = ContactEntries.Complete with { Name = new string('n', ContactProfile.NameMaxLength), JobTitle = new string('j', ContactProfile.JobTitleMaxLength) };

        var profile = ContactProfile.From(entry).Value;

        Assert.Equal((entry.Name, entry.JobTitle), (profile.Name, profile.JobTitle));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \r\n\t")]
    public void From_ContactWithoutAName_IsRefusedBesideTheName(string? name)
    {
        AssertRefused(ContactEntries.Complete with { Name = name }, ContactErrors.NameRequired, "Name");
    }

    [Fact]
    public void From_TextLongerThanItsField_IsRefusedBesideIt()
    {
        AssertRefused(ContactEntries.Complete with { Name = new string('n', ContactProfile.NameMaxLength + 1) }, ContactErrors.NameTooLong, "Name");
        AssertRefused(ContactEntries.Complete with { JobTitle = new string('j', ContactProfile.JobTitleMaxLength + 1) }, ContactErrors.JobTitleTooLong, "JobTitle");
    }

    [Theory]
    [InlineData("priya.nair")]
    [InlineData("priya nair@example.com")]
    [InlineData("Priya Nair <priya.nair@example.com>")]
    public void From_MalformedEmail_IsRefusedBesideTheEmail(string workEmail)
    {
        AssertRefused(ContactEntries.Complete with { WorkEmail = workEmail }, ContactErrors.WorkEmailInvalid, "WorkEmail");
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("call the reception")]
    public void From_MalformedPhoneNumber_IsRefusedBesideTheNumber(string phoneNumber)
    {
        AssertRefused(ContactEntries.Complete with { PhoneNumber = phoneNumber }, ContactErrors.PhoneNumberInvalid, "PhoneNumber");
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(" ", "\t")]
    public void From_ContactWithNeitherAnEmailNorAPhoneNumber_IsRefusedBesideThePhoneNumber(string? workEmail, string? phoneNumber)
    {
        AssertRefused(ContactEntries.Complete with { WorkEmail = workEmail, PhoneNumber = phoneNumber }, ContactErrors.EmailOrPhoneRequired, "PhoneNumber");
    }

    private static void AssertRefused(ContactEntry entry, Error error, string member)
    {
        var refused = ContactProfile.From(entry);

        Assert.Equal(error, refused.Error);
        Assert.Equal(member, Assert.Single(error.Fields.Keys));
    }
}

using Dewiride.Erp.BuildingBlocks.Email.Content;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Application.Reminding;
using Dewiride.Erp.Modules.Identity.Users.Contracts.People;

namespace Dewiride.Erp.Modules.Clients.Core.UnitTests.Engagements.Application.Reminding;

public sealed class EngagementEmailTextsTests
{
    private static readonly EndingEngagement Ending = new(
        Id: Guid.CreateVersion7(),
        Name: "Website rebuild",
        EndsOn: new DateOnly(2027, 1, 31),
        ReminderDays: 30,
        OrderNumber: "PO-14",
        OrderDate: new DateOnly(2026, 3, 5),
        ResponsibleId: Guid.CreateVersion7(),
        ClientId: Guid.CreateVersion7(),
        ClientName: "Sahyadri Foods Private Limited");

    private static readonly PersonRecord Anita = new(Ending.ResponsibleId, "Anita Rao", "anita.rao@example.com", [], IsActive: true);

    private static readonly PersonContact Vikram = new(Guid.CreateVersion7(), "Vikram Iyer", "vikram.iyer@example.com");

    [Fact]
    public void ToResponsible_ContractOfTheirs_SaysWhatEndsWhenAndOpensTheContract()
    {
        var email = EngagementEmailTexts.ToResponsible(Ending, Anita, mayOpen: true);

        Assert.Equal(("clients.core.engagement-ending", $"{Ending.Id}:2027-01-31:{Anita.Id}"), (email.Kind, email.Key));
        Assert.Equal("Website rebuild for Sahyadri Foods Private Limited ends on 31 January 2027", email.Subject);
        Assert.Equal([new EmailRecipient("Anita Rao", "anita.rao@example.com")], email.Recipients);
        Assert.Equal(("Clients", "Website rebuild ends on 31 January 2027"), (email.Content.Area, email.Content.Heading));
        Assert.Collection(
            email.Content.Blocks,
            facts => Assert.Equal(
                [
                    new EmailFact("Client", "Sahyadri Foods Private Limited"),
                    new EmailFact("Contract", "Website rebuild"),
                    new EmailFact("Last day", "Sunday, 31 January 2027"),
                    new EmailFact("Client's order", "PO-14 of 5 March 2026"),
                ],
                Assert.IsType<EmailFacts>(facts).Facts),
            paragraph => Assert.Equal(new EmailParagraph("If the contract goes on after that day, agree that with the client and change the last day in the ERP."), paragraph),
            button => Assert.Equal(new EmailButton("Open the contract", $"/clients/core/clients/{Ending.ClientId}/engagements/{Ending.Id}"), button),
            note => Assert.Equal(new EmailNote("You get this email because you are responsible for this contract."), note));
    }

    [Fact]
    public void ToResponsible_SomebodyWhoMayNotSeeTheClient_HasNoButtonThatWouldRefuseThem()
    {
        var email = EngagementEmailTexts.ToResponsible(Ending, Anita, mayOpen: false);

        Assert.DoesNotContain(email.Content.Blocks, block => block is EmailButton);
        Assert.Equal(new EmailNote("You get this email because you are responsible for this contract."), email.Content.Blocks[^1]);
    }

    [Theory]
    [InlineData("PO-14", "PO-14")]
    [InlineData(null, null)]
    public void ToResponsible_OrderWithoutADateOrNoOrder_SaysOnlyWhatIsKnown(string? orderNumber, string? shown)
    {
        var email = EngagementEmailTexts.ToResponsible(Ending with { OrderNumber = orderNumber, OrderDate = null }, Anita, mayOpen: true);

        Assert.Equal(shown, Assert.IsType<EmailFacts>(email.Content.Blocks[0]).Facts.SingleOrDefault(fact => fact.Label == "Client's order")?.Value);
    }

    [Theory]
    [InlineData("Anita Rao", "Anita Rao, who is responsible for this contract, cannot sign in to the ERP. Every administrator gets this email in their place.")]
    [InlineData(null, "The person responsible for this contract cannot sign in to the ERP. Every administrator gets this email in their place.")]
    public void ToAdministrator_InTheResponsiblePersonsPlace_SaysWhomTheErpCannotReach(string? responsible, string note)
    {
        var email = EngagementEmailTexts.ToAdministrator(Ending, Vikram, responsible);

        Assert.Equal($"{Ending.Id}:2027-01-31:{Vikram.ObjectId}", email.Key);
        Assert.Equal([new EmailRecipient("Vikram Iyer", "vikram.iyer@example.com")], email.Recipients);
        Assert.Contains(email.Content.Blocks, block => block is EmailButton);
        Assert.Equal(new EmailNote(note), email.Content.Blocks[^1]);
    }
}

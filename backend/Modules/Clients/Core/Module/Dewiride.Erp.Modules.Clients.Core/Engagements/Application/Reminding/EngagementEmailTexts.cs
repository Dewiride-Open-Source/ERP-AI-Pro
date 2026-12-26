using System.Globalization;
using Dewiride.Erp.BuildingBlocks.Email.Content;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Queueing;
using Dewiride.Erp.Modules.Identity.Users.Contracts.People;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Application.Reminding;

// Each email goes to one person, so its key names the contract, its last day and that person: a person is told once of a last day, and
// is told again when it moves. The page the button opens shows amounts, so only somebody who may see the client gets the button.
internal static class EngagementEmailTexts
{
    public const string Kind = "clients.core.engagement-ending";

    private const string Area = "Clients";

    public static EmailDraft ToResponsible(EndingEngagement engagement, PersonRecord person, bool mayOpen)
    {
        ArgumentNullException.ThrowIfNull(engagement);
        ArgumentNullException.ThrowIfNull(person);

        return Draft(engagement, person.Id, new EmailRecipient(person.DisplayName, person.WorkEmail), mayOpen, "You get this email because you are responsible for this contract.");
    }

    public static EmailDraft ToAdministrator(EndingEngagement engagement, PersonContact administrator, string? responsible)
    {
        ArgumentNullException.ThrowIfNull(engagement);
        ArgumentNullException.ThrowIfNull(administrator);

        var who = responsible is null ? "The person responsible for this contract" : $"{responsible}, who is responsible for this contract,";

        return Draft(
            engagement,
            administrator.ObjectId,
            new EmailRecipient(administrator.DisplayName, administrator.WorkEmail),
            mayOpen: true,
            $"{who} cannot sign in to the ERP. Every administrator gets this email in their place.");
    }

    private static EmailDraft Draft(EndingEngagement engagement, Guid recipientId, EmailRecipient recipient, bool mayOpen, string reason)
    {
        var facts = new List<EmailFact>
        {
            new("Client", engagement.ClientName),
            new("Contract", engagement.Name),
            new("Last day", engagement.EndsOn.ToString("dddd, d MMMM yyyy", CultureInfo.InvariantCulture)),
        };
        if (engagement.OrderNumber is { } order)
        {
            facts.Add(new EmailFact("Client's order", engagement.OrderDate is { } date ? $"{order} of {Day(date)}" : order));
        }

        var blocks = new List<EmailBlock>
        {
            new EmailFacts(facts),
            new EmailParagraph("If the contract goes on after that day, agree that with the client and change the last day in the ERP."),
        };
        if (mayOpen)
        {
            blocks.Add(new EmailButton("Open the contract", $"/clients/core/clients/{engagement.ClientId:D}/engagements/{engagement.Id:D}"));
        }

        blocks.Add(new EmailNote(reason));

        return new EmailDraft(
            Kind,
            string.Create(CultureInfo.InvariantCulture, $"{engagement.Id:D}:{engagement.EndsOn:yyyy-MM-dd}:{recipientId:D}"),
            [recipient],
            $"{engagement.Name} for {engagement.ClientName} ends on {Day(engagement.EndsOn)}",
            new EmailContent(Area, $"{engagement.Name} ends on {Day(engagement.EndsOn)}", blocks));
    }

    private static string Day(DateOnly date) => date.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
}

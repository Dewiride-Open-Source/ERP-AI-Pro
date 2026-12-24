using Dewiride.Erp.BuildingBlocks.Email;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Log;

namespace Dewiride.Erp.Modules.Platform.Email.UnitTests.Messages.Application;

internal static class EmailSamples
{
    public static readonly EmailDeliveryDetails Delivery = new(EmailDelivery.Microsoft365, "erp@example.com", "Example ERP", null);

    public static EmailDetails Email(EmailState state) =>
        new(
            EmailMessageId.Create(),
            "platform.approvals.step-waiting",
            [new EmailRecipient("Asha Rao", "asha@example.com")],
            "Approval needed: Bill approval",
            0,
            new DateTimeOffset(2026, 12, 24, 4, 30, 0, TimeSpan.Zero),
            state,
            state == EmailState.Sent ? new DateTimeOffset(2026, 12, 24, 4, 30, 2, TimeSpan.Zero) : null,
            null,
            state == EmailState.Failed ? EmailErrors.Rejected : null);
}

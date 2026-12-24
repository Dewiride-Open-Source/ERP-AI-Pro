namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Email;

// A pass of the relay hands over every email waiting in the shared table, so the tests that queue emails, the approvals' among
// them, run one after another; no other test of the process queues one, so they run beside the other collections.
[CollectionDefinition(Name)]
public sealed class EmailHolders
{
    public const string Name = "Emails";
}

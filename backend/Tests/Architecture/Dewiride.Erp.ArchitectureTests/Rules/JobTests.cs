using Dewiride.Erp.ArchitectureRules.Rules;
using Dewiride.Erp.ArchitectureTests.Rules.Probes.Events;
using Dewiride.Erp.ArchitectureTests.Rules.Probes.Integration.Consumers;
using Dewiride.Erp.BuildingBlocks.Email.Sending;
using Dewiride.Erp.BuildingBlocks.IntegrationEvents.Persistence;
using Dewiride.Erp.BuildingBlocks.IntegrationEvents.Subscribing;

namespace Dewiride.Erp.ArchitectureTests.Rules;

public sealed class JobTests(CommunityScope scope) : JobRules(scope), IClassFixture<CommunityScope>
{
    private static readonly Type ProbeDelivery = typeof(IntegrationEventDeliveryJob<ProbeEvents.LedgerPosted, ProbeConsumers.LedgerPostedRecorder>);

    [Fact]
    public async Task ActivationProblems_ProbeDeliveryJobs_AcceptASubscriberTheHostCanBuildAndRefuseOneItCannot()
    {
        var unbuildable = typeof(IntegrationEventDeliveryJob<ProbeEvents.LedgerPosted, ProbeConsumers.LedgerPostedChecker>);

        Assert.Empty(await ActivationProblemsAsync([("probe.ledgers.ledger-posted-recorder", ProbeDelivery)]));
        Assert.Contains(typeof(ProbeConsumers.LedgerPostedChecker).FullName!, Assert.Single(await ActivationProblemsAsync([("probe.ledgers.ledger-posted-checker", unbuildable)])), StringComparison.Ordinal);
    }

    [Fact]
    public void OutsideTheirOwner_ProbeDeliveryJob_IsNamedUnderItsSubscribersPrefix()
    {
        static string? PrefixOfTheProbe(Type owner) => owner == typeof(ProbeConsumers.LedgerPostedRecorder) ? "probe.ledgers." : null;

        Assert.Empty(OutsideTheirOwner([("probe.ledgers.ledger-posted-recorder", ProbeDelivery)], PrefixOfTheProbe));
        Assert.Single(OutsideTheirOwner([("probe.other.ledger-posted-recorder", ProbeDelivery)], PrefixOfTheProbe));
    }

    [Fact]
    public void OutsideTheirOwner_ABuildingBlocksJob_IsNamedUnderThePlatformAndItsConcern()
    {
        Assert.Empty(OutsideTheirOwner([("platform.email.send", typeof(SendEmailJob)), ("platform.integration-events.relay", typeof(OutboxMessage))], PrefixOf));
        Assert.Single(OutsideTheirOwner([("platform.jobs.send", typeof(SendEmailJob))], PrefixOf));
        Assert.Single(OutsideTheirOwner([("platform.email.send", typeof(JobTests))], PrefixOf));
    }
}

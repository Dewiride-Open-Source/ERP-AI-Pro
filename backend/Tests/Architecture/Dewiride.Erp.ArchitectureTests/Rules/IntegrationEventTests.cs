using Dewiride.Erp.ArchitectureRules.Rules;
using Dewiride.Erp.ArchitectureTests.Rules.Probes.Events;
using Dewiride.Erp.ArchitectureTests.Rules.Probes.Integration.Consumers;
using Dewiride.Erp.ArchitectureTests.Rules.Probes.Integration.Publishers;
using Dewiride.Erp.ArchitectureTests.Rules.Probes.Persistence;
using Dewiride.Erp.BuildingBlocks.IntegrationEvents.Publishing;
using Dewiride.Erp.BuildingBlocks.IntegrationEvents.Subscribing;
using Dewiride.Erp.BuildingBlocks.Kernel.Events;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.ArchitectureTests.Rules;

// No product module publishes or subscribes yet, so every rule also runs over the probes of Rules/Probes and of this class, where it
// must accept the probe that keeps it and refuse each that breaks it.
public sealed class IntegrationEventTests(CommunityScope scope) : IntegrationEventRules(scope), IClassFixture<CommunityScope>
{
    private const string ProbePrefix = "probe.ledgers.";

    private static readonly string[] LooseMembers = ["Amount", "Kind", "Note", "Tags", "Total"];

    [Fact]
    public void EventProblems_ProbeEvents_AcceptThePlainEventAndRefuseEachBrokenRule()
    {
        Assert.Empty(EventProblems([typeof(ProbeEvents.LedgerPosted)], _ => ProbePrefix, _ => true));
        Assert.Contains(EventProblems([typeof(ProbeEvents.LedgerOpened)], _ => ProbePrefix, _ => true), problem => problem.Contains("not a public sealed record", StringComparison.Ordinal));
        Assert.Contains(EventProblems([typeof(ProbeEvents.LedgerArchived)], _ => ProbePrefix, _ => true), problem => problem.Contains("not a public sealed record", StringComparison.Ordinal));
        Assert.Contains(EventProblems([typeof(ProbeEvents.LedgerHidden)], _ => ProbePrefix, _ => true), problem => problem.Contains("not a public sealed record", StringComparison.Ordinal));
        Assert.Contains(EventProblems([typeof(ProbeEvents.LedgerClosedElsewhere)], _ => ProbePrefix, _ => true), problem => problem.Contains("outside its module's prefix", StringComparison.Ordinal));
        Assert.Contains(EventProblems([typeof(ProbeEvents.LedgerPostedV2)], _ => ProbePrefix, _ => true), problem => problem.Contains("a version instead of a meaning", StringComparison.Ordinal));
        Assert.Contains(EventProblems([typeof(ProbeEvents.LedgerMisnamed)], _ => ProbePrefix, _ => true), problem => problem.Contains("not three lower-case kebab segments", StringComparison.Ordinal));
        Assert.Contains(EventProblems([typeof(MisplacedEvent)], _ => ProbePrefix, _ => true), problem => problem.Contains("not in an Events namespace", StringComparison.Ordinal));
        Assert.Contains(EventProblems([typeof(ProbeEvents.LedgerPosted)], _ => ProbePrefix, _ => false), problem => problem.Contains("not declared in a module's Contracts", StringComparison.Ordinal));
        Assert.Equal(LooseMembers, EventProblems([typeof(ProbeEvents.LedgerNoted)], _ => ProbePrefix, _ => true).Select(MemberOf).Order(StringComparer.Ordinal));
        Assert.Equal(["Comment"], EventProblems([typeof(ProbeEvents.LedgerCommented)], _ => ProbePrefix, _ => true).Select(MemberOf));
        Assert.Contains(EventProblems([typeof(ProbeEvents.LedgerRelabelled)], _ => ProbePrefix, _ => true), problem => problem.Contains("LedgerId names a converter of its own", StringComparison.Ordinal));
        Assert.Contains(EventProblems([typeof(ProbeEvents.LedgerRewritten)], _ => ProbePrefix, _ => true), problem => problem.Contains("LedgerRewritten names a converter of its own", StringComparison.Ordinal));
        Assert.Contains(EventProblems([typeof(ProbeEvents.LedgerExtended)], _ => ProbePrefix, _ => true), problem => problem.Contains("Rest keeps members its type does not declare", StringComparison.Ordinal));
        Assert.False(IsInContractsAssembly(typeof(ProbeEvents.LedgerPosted)));
    }

    [Fact]
    public void SharedNames_TwoEventsOfOneName_AreReported()
    {
        Assert.Equal(["probe.ledgers.ledger-posted"], SharedNames([typeof(ProbeEvents.LedgerPosted), typeof(ProbeEvents.LedgerPostedAgain), typeof(ProbeEvents.LedgerOpened)]));
        Assert.Empty(SharedNames([typeof(ProbeEvents.LedgerPosted), typeof(ProbeEvents.LedgerOpened)]));
    }

    [Fact]
    public void SubscriberProblems_ProbeSubscribers_AcceptTheSealedConsumerAndRefuseTheOthers()
    {
        Assert.True(IsSubscriber(typeof(ProbeConsumers.LedgerPostedRecorder)));
        Assert.Empty(SubscriberProblems([typeof(ProbeConsumers.LedgerPostedRecorder)]));
        Assert.Single(SubscriberProblems([typeof(ProbeConsumers.LedgerPostedAuditor)]));
        Assert.Single(SubscriberProblems([typeof(MisplacedSubscriber)]));
    }

    [Fact]
    public void PublisherProblems_ProbePublishers_AcceptThePublisherOfIntegrationPublishersAndRefuseAnyOther()
    {
        Assert.True(IsPublisher(typeof(ProbePublishers.LedgerPostedPublisher)));
        Assert.Empty(PublisherProblems([typeof(ProbePublishers.LedgerPostedPublisher)]));
        Assert.Single(PublisherProblems([typeof(MisplacedPublisher)]));
    }

    [Fact]
    public void UnrecordedSubscriptions_ProbeContexts_AcceptAContextWithProcessedRecordsAndRefuseAnyOther()
    {
        using var recording = new ProbeContexts.Recording();
        using var outboxOnly = new ProbeContexts.OutboxOnly();

        Assert.Empty(UnrecordedSubscriptions([typeof(ProbeConsumers.LedgerPostedRecorder)], _ => recording.Model));
        Assert.Single(UnrecordedSubscriptions([typeof(ProbeConsumers.LedgerPostedRecorder)], _ => outboxOnly.Model));
        Assert.Single(UnrecordedSubscriptions([typeof(ProbeConsumers.LedgerPostedRecorder)], _ => null));
    }

    [Fact]
    public void TableProblems_ProbeContexts_AcceptTheConfiguredTablesAndRefuseRemappedOnes()
    {
        using var recording = new ProbeContexts.Recording();
        using var remapped = new ProbeContexts.Remapped();
        using var rekeyed = new ProbeContexts.Rekeyed();

        Assert.Empty(TableProblems(recording.Model, ProbeContexts.Recording.SchemaName));
        Assert.Equal(3, TableProblems(remapped.Model, ProbeContexts.Remapped.SchemaName).Count);
        var rekeyedProblems = TableProblems(rekeyed.Model, ProbeContexts.Rekeyed.SchemaName);
        Assert.Equal(2, rekeyedProblems.Count);
        Assert.Contains(rekeyedProblems, problem => problem.Contains("filtered indexes", StringComparison.Ordinal));
        Assert.Contains(rekeyedProblems, problem => problem.Contains("keyed by event and subscriber", StringComparison.Ordinal));
    }

    [Fact]
    public void OwnerOf_DeliveryJob_IsItsSubscriberAndAnyOtherJobItself()
    {
        Assert.Equal(typeof(ProbeConsumers.LedgerPostedRecorder), JobRules.OwnerOf(typeof(IntegrationEventDeliveryJob<ProbeEvents.LedgerPosted, ProbeConsumers.LedgerPostedRecorder>)));
        Assert.Equal(typeof(MisplacedPublisher), JobRules.OwnerOf(typeof(MisplacedPublisher)));
    }

    private static string MemberOf(string problem) => problem[(problem.LastIndexOf('.', problem.IndexOf(" is a ", StringComparison.Ordinal)) + 1)..problem.IndexOf(" is a ", StringComparison.Ordinal)];

    public sealed record MisplacedEvent(Guid LedgerId) : IIntegrationEvent
    {
        public static string Name => "probe.ledgers.ledger-misplaced";
    }

    public sealed class MisplacedSubscriber : IIntegrationEventHandler<ProbeEvents.LedgerPosted>
    {
        public Task<Result> HandleAsync(ProbeEvents.LedgerPosted integrationEvent, IntegrationEventContext context, CancellationToken cancellationToken) => Task.FromResult(Result.Success());
    }

    public sealed class MisplacedPublisher(IIntegrationEventPublisher publisher)
    {
        public IIntegrationEventPublisher Publisher { get; } = publisher;
    }
}

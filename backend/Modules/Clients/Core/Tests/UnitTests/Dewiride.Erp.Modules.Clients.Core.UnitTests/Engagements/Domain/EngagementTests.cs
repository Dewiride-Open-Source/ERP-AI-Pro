using Dewiride.Erp.BuildingBlocks.Kernel.Monetary;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Milestones;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Rates;

namespace Dewiride.Erp.Modules.Clients.Core.UnitTests.Engagements.Domain;

public sealed class EngagementTests
{
    [Theory]
    [InlineData(nameof(BillingMethod.FixedPrice))]
    [InlineData(nameof(BillingMethod.Monthly))]
    [InlineData(nameof(BillingMethod.TimeWorked))]
    [InlineData(nameof(BillingMethod.Milestones))]
    public void Agree_ClientAndTerms_IsAContractOfTheClientWithItsRowsUnderVersion7Ids(string billing)
    {
        var client = ClientId.Create();
        var terms = TermsOf(EngagementEntries.Of(billing));

        var engagement = Engagement.Agree(client, terms).Value;

        Assert.Equal((client, 7), (engagement.ClientId, engagement.Id.Value.Version));
        AssertDescribes(terms, engagement);
        Assert.All(engagement.Rates, rate => Assert.Equal((engagement.Id, 7), (rate.EngagementId, rate.Id.Value.Version)));
        Assert.All(engagement.Milestones, milestone => Assert.Equal((engagement.Id, 7), (milestone.EngagementId, milestone.Id.Value.Version)));
    }

    [Fact]
    public void Describe_RatesChanged_KeepsTheRateOfADesignationAndDayAndAnswersTheOnesLeftOut()
    {
        var engagement = Engagement.Agree(ClientId.Create(), TermsOf(EngagementEntries.TimeWorked)).Value;
        var (kept, leftOut, repriced) = (engagement.Rates[0], engagement.Rates[1], engagement.Rates[2]);
        var terms = TermsOf(EngagementEntries.TimeWorked with
        {
            Rates =
            [
                new RateEntry(EngagementEntries.Designer, RateUnit.Hour, 2_400m, EngagementEntries.FirstDay),
                new RateEntry(EngagementEntries.Developer, RateUnit.Hour, 3_000m, new DateOnly(2027, 5, 1)),
                EngagementEntries.TimeWorked.Rates[0],
            ],
        });

        var answered = engagement.Describe(terms).Value;

        Assert.Same(leftOut, Assert.Single(answered.Rates));
        Assert.Empty(answered.Milestones);
        Assert.Equal(3, engagement.Rates.Count);
        Assert.Contains(kept, engagement.Rates);
        Assert.Contains(repriced, engagement.Rates);
        Assert.Equal((RateUnit.Hour, new Money(2_400m, Currency.Inr)), (repriced.Unit, repriced.Amount));
        AssertDescribes(terms, engagement);
    }

    [Fact]
    public void Describe_MilestonesChanged_KeepsTheOnesItNamesAndAnswersTheOnesLeftOut()
    {
        var engagement = Engagement.Agree(ClientId.Create(), TermsOf(EngagementEntries.InMilestones)).Value;
        var (leftOut, kept) = (engagement.Milestones[0], engagement.Milestones[1]);
        var terms = TermsOf(EngagementEntries.InMilestones with
        {
            Milestones =
            [
                new MilestoneEntry(Id: null, "First pages", 50_000m, new DateOnly(2027, 3, 1)),
                new MilestoneEntry(kept.Id.Value, "Site live and handed over", 200_000m, new DateOnly(2027, 7, 15)),
            ],
        });

        var answered = engagement.Describe(terms).Value;

        Assert.Same(leftOut, Assert.Single(answered.Milestones));
        Assert.Empty(answered.Rates);
        Assert.Contains(kept, engagement.Milestones);
        Assert.Equal(("Site live and handed over", new Money(200_000m, Currency.Inr), new DateOnly(2027, 7, 15)), (kept.Name, kept.Amount, kept.ExpectedOn));
        AssertDescribes(terms, engagement);
    }

    [Fact]
    public void Describe_AnotherWayOfBilling_LeavesOutEveryRateAndTakesTheAmount()
    {
        var engagement = Engagement.Agree(ClientId.Create(), TermsOf(EngagementEntries.TimeWorked)).Value;
        var rates = engagement.Rates.ToList();
        var terms = TermsOf(EngagementEntries.Monthly);

        var answered = engagement.Describe(terms).Value;

        Assert.Equal(rates, answered.Rates);
        AssertDescribes(terms, engagement);
    }

    [Fact]
    public void Describe_MilestoneTheContractDoesNotHaveOrNamedTwice_IsRefusedBesideItAndChangesNothing()
    {
        var before = TermsOf(EngagementEntries.InMilestones);
        var engagement = Engagement.Agree(ClientId.Create(), before).Value;
        var own = engagement.Milestones[0].Id.Value;

        foreach (var second in new[] { Guid.CreateVersion7(), own })
        {
            var terms = TermsOf(EngagementEntries.InMilestones with
            {
                Name = "Another name",
                Milestones = [new MilestoneEntry(own, "Design", 1m, EngagementEntries.FirstDay), new MilestoneEntry(second, "Site", 1m, EngagementEntries.LastDay)],
            });

            var refused = engagement.Describe(terms).Error;

            Assert.NotNull(refused);
            Assert.Equal(("engagement.milestone-unknown", "Milestones[1].Id"), (refused.Code, Assert.Single(refused.Fields.Keys)));
            AssertDescribes(before, engagement);
        }
    }

    [Fact]
    public void Agree_MilestoneWithAnId_IsRefusedBecauseANewContractHasNone()
    {
        var terms = TermsOf(EngagementEntries.InMilestones with { Milestones = [new MilestoneEntry(Guid.CreateVersion7(), "Design", 1m, EngagementEntries.FirstDay)] });

        Assert.Equal("engagement.milestone-unknown", Engagement.Agree(ClientId.Create(), terms).Error?.Code);
    }

    [Fact]
    public void Describe_TermsInAnotherCurrency_Throws()
    {
        var engagement = Engagement.Agree(ClientId.Create(), TermsOf(EngagementEntries.FixedPrice)).Value;
        var terms = EngagementTerms.From(EngagementEntries.FixedPrice, Currency.Usd).Value;

        Assert.Throws<ArgumentException>(() => engagement.Describe(terms));
    }

    private static EngagementTerms TermsOf(EngagementEntry entry) => EngagementTerms.From(entry, Currency.Inr).Value;

    private static void AssertDescribes(EngagementTerms terms, Engagement engagement)
    {
        foreach (var expected in typeof(EngagementTerms).GetProperties().Where(property => property.Name is not (nameof(EngagementTerms.Rates) or nameof(EngagementTerms.Milestones))))
        {
            var actual = typeof(Engagement).GetProperty(expected.Name);
            Assert.NotNull(actual);
            Assert.Equal(expected.GetValue(terms), actual.GetValue(engagement));
        }

        Assert.Equal(
            terms.Rates.OrderBy(rate => rate.DesignationId).ThenBy(rate => rate.EffectiveFrom),
            engagement.Rates.Select(rate => new AgreedRate(rate.DesignationId, rate.Unit, rate.Amount, rate.EffectiveFrom)).OrderBy(rate => rate.DesignationId).ThenBy(rate => rate.EffectiveFrom));
        Assert.Equal(
            terms.Milestones.Select(milestone => (milestone.Name, milestone.Amount, milestone.ExpectedOn)).Order(),
            engagement.Milestones.Select(milestone => (milestone.Name, milestone.Amount, milestone.ExpectedOn)).Order());
    }
}

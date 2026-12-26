using Dewiride.Erp.BuildingBlocks.Kernel.Monetary;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Milestones;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Rates;

namespace Dewiride.Erp.Modules.Clients.Core.UnitTests.Engagements.Domain;

public sealed class EngagementTermsTests
{
    [Fact]
    public void From_ContractAtAFixedPrice_KeepsEveryValueInOneForm()
    {
        var entry = EngagementEntries.FixedPrice with { Name = "  Website\r\n rebuild ", OrderNumber = " PO 14\t/  2027 " };

        var terms = EngagementTerms.From(entry, Currency.Inr).Value;

        Assert.Equal(("Website rebuild", "PO 14 / 2027"), (terms.Name, terms.OrderNumber));
        Assert.Equal((entry.StartsOn, entry.EndsOn, entry.OrderDate), (terms.StartsOn, terms.EndsOn, terms.OrderDate));
        Assert.Equal((BillingMethod.FixedPrice, Currency.Inr, new Money(250_000m, Currency.Inr)), (terms.Billing, terms.Currency, terms.Amount));
        Assert.Equal((entry.ResponsibleId, 30), (terms.ResponsibleId, terms.ReminderDays));
        Assert.Empty(terms.Rates);
        Assert.Empty(terms.Milestones);
    }

    [Fact]
    public void From_ContractBilledByTheMonth_HasItsAmountInTheCurrencyOfTheClient()
    {
        var terms = EngagementTerms.From(EngagementEntries.Monthly, Currency.Usd).Value;

        Assert.Equal((BillingMethod.Monthly, new Money(40_000.50m, Currency.Usd)), (terms.Billing, terms.Amount));
    }

    [Fact]
    public void From_ContractBilledByTheTimeWorked_HasItsRatesAndNoAmountOfItsOwn()
    {
        var terms = EngagementTerms.From(EngagementEntries.TimeWorked, Currency.Usd).Value;

        Assert.Null(terms.Amount);
        Assert.Empty(terms.Milestones);
        Assert.Equal(
            [
                new AgreedRate(EngagementEntries.Developer, RateUnit.Hour, new Money(2_500m, Currency.Usd), EngagementEntries.FirstDay),
                new AgreedRate(EngagementEntries.Developer, RateUnit.Hour, new Money(2_750.50m, Currency.Usd), new DateOnly(2027, 4, 1)),
                new AgreedRate(EngagementEntries.Designer, RateUnit.Day, new Money(18_000m, Currency.Usd), EngagementEntries.FirstDay),
            ],
            terms.Rates);
    }

    [Fact]
    public void From_ContractBilledByMilestones_HasThemWithTheirNamesInOneForm()
    {
        var known = Guid.CreateVersion7();
        var entry = EngagementEntries.InMilestones with
        {
            Milestones = [new MilestoneEntry(known, " Design\n approved ", 75_000m, EngagementEntries.FirstDay), new MilestoneEntry(Id: null, "Site live", 0.01m, EngagementEntries.LastDay)],
        };

        var terms = EngagementTerms.From(entry, Currency.Inr).Value;

        Assert.Null(terms.Amount);
        Assert.Empty(terms.Rates);
        Assert.Equal(
            [
                new AgreedMilestone(EngagementMilestoneId.From(known), "Design approved", new Money(75_000m, Currency.Inr), EngagementEntries.FirstDay),
                new AgreedMilestone(Id: null, "Site live", new Money(0.01m, Currency.Inr), EngagementEntries.LastDay),
            ],
            terms.Milestones);
    }

    [Fact]
    public void From_OnlyWhatIsRequired_HasNoEndNoOrderAndNoReminder()
    {
        var entry = EngagementEntries.FixedPrice with { EndsOn = null, OrderNumber = " \t", OrderDate = null, ReminderDays = null };

        var terms = EngagementTerms.From(entry, Currency.Inr).Value;

        Assert.Equal((null, null, null, null), (terms.EndsOn, terms.OrderNumber, terms.OrderDate, terms.ReminderDays));
    }

    [Fact]
    public void From_ValuesAtTheirLimits_AreKeptWhole()
    {
        var entry = EngagementEntries.FixedPrice with
        {
            Name = new string('n', EngagementTerms.NameMaxLength),
            EndsOn = EngagementEntries.FirstDay,
            Amount = EngagementTerms.MaxAmount,
            OrderNumber = new string('9', EngagementTerms.OrderNumberMaxLength),
            ReminderDays = EngagementTerms.MaxReminderDays,
        };

        var terms = EngagementTerms.From(entry, Currency.Inr).Value;

        Assert.Equal((entry.Name, entry.OrderNumber), (terms.Name, terms.OrderNumber));
        Assert.Equal((entry.EndsOn, entry.ReminderDays, new Money(EngagementTerms.MaxAmount, Currency.Inr)), (terms.EndsOn, terms.ReminderDays, terms.Amount));
        Assert.Equal(0, EngagementTerms.From(entry with { ReminderDays = 0 }, Currency.Inr).Value.ReminderDays);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \r\n\t")]
    public void From_ContractWithoutAName_IsRefusedBesideTheName(string? name)
    {
        AssertRefused(EngagementEntries.FixedPrice with { Name = name }, "engagement.name-required", "Name");
    }

    [Fact]
    public void From_TextLongerThanItsField_IsRefusedBesideIt()
    {
        var longName = new string('n', EngagementTerms.NameMaxLength + 1);

        AssertRefused(EngagementEntries.FixedPrice with { Name = longName }, "engagement.name-too-long", "Name");
        AssertRefused(EngagementEntries.FixedPrice with { OrderNumber = new string('9', EngagementTerms.OrderNumberMaxLength + 1) }, "engagement.order-number-too-long", "OrderNumber");
        AssertRefused(WithTheSecondMilestone(milestone => milestone with { Name = longName }), "engagement.milestone-name-too-long", "Milestones[1].Name");
    }

    [Fact]
    public void From_EndBeforeTheStart_IsRefusedBesideTheEnd()
    {
        AssertRefused(EngagementEntries.FixedPrice with { EndsOn = EngagementEntries.FirstDay.AddDays(-1) }, "engagement.ends-before-start", "EndsOn");
    }

    [Theory]
    [InlineData(nameof(BillingMethod.FixedPrice), "A contract at a fixed price has the price.")]
    [InlineData(nameof(BillingMethod.Monthly), "A contract billed by the month has the amount a month.")]
    public void From_ContractWithoutTheAmountItsBillingNeeds_IsRefusedInWordsOfItsBilling(string billing, string message)
    {
        var refused = AssertRefused(EngagementEntries.Of(billing) with { Amount = null }, "engagement.amount-required", "Amount");

        Assert.Equal(message, refused.Message);
    }

    [Theory]
    [InlineData(nameof(BillingMethod.TimeWorked))]
    [InlineData(nameof(BillingMethod.Milestones))]
    public void From_AmountTheBillingHasNoUseFor_IsRefusedBesideIt(string billing)
    {
        AssertRefused(EngagementEntries.Of(billing) with { Amount = 1m }, "engagement.amount-not-of-billing", "Amount");
    }

    [Theory]
    [InlineData(nameof(BillingMethod.FixedPrice))]
    [InlineData(nameof(BillingMethod.Monthly))]
    [InlineData(nameof(BillingMethod.Milestones))]
    public void From_RatesTheBillingHasNoUseFor_AreRefusedBesideTheRates(string billing)
    {
        AssertRefused(EngagementEntries.Of(billing) with { Rates = EngagementEntries.TimeWorked.Rates }, "engagement.rates-not-of-billing", "Rates");
    }

    [Theory]
    [InlineData(nameof(BillingMethod.FixedPrice))]
    [InlineData(nameof(BillingMethod.Monthly))]
    [InlineData(nameof(BillingMethod.TimeWorked))]
    public void From_MilestonesTheBillingHasNoUseFor_AreRefusedBesideTheMilestones(string billing)
    {
        AssertRefused(EngagementEntries.Of(billing) with { Milestones = EngagementEntries.InMilestones.Milestones }, "engagement.milestones-not-of-billing", "Milestones");
    }

    [Fact]
    public void From_ContractWithoutTheRowsItsBillingNeeds_IsRefusedBesideThem()
    {
        AssertRefused(EngagementEntries.TimeWorked with { Rates = [] }, "engagement.rates-required", "Rates");
        AssertRefused(EngagementEntries.InMilestones with { Milestones = [] }, "engagement.milestones-required", "Milestones");
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-0.01")]
    [InlineData("1000000000000")]
    public void From_AmountOutsideItsRange_IsRefusedBesideTheAmountItIs(string entered)
    {
        var amount = decimal.Parse(entered, System.Globalization.CultureInfo.InvariantCulture);

        AssertRefused(EngagementEntries.FixedPrice with { Amount = amount }, "engagement.amount-out-of-range", "Amount");
        AssertRefused(WithTheSecondRate(rate => rate with { Amount = amount }), "engagement.amount-out-of-range", "Rates[1].Amount");
        AssertRefused(WithTheSecondMilestone(milestone => milestone with { Amount = amount }), "engagement.amount-out-of-range", "Milestones[1].Amount");
    }

    [Theory]
    [InlineData("INR", "10.55", "10.555", "An amount in INR has at most 2 decimal places.")]
    [InlineData("JPY", "10", "10.5", "An amount in JPY has no decimal places.")]
    [InlineData("KWD", "10.555", "10.5555", "An amount in KWD has at most 3 decimal places.")]
    public void From_AmountOfMoreDecimalPlacesThanItsCurrency_IsRefusedInWordsOfTheCurrency(string code, string kept, string refused, string message)
    {
        var currency = Currency.FromCode(code);
        var tooPrecise = decimal.Parse(refused, System.Globalization.CultureInfo.InvariantCulture);
        var fits = decimal.Parse(kept, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Equal(new Money(fits, currency), EngagementTerms.From(EngagementEntries.FixedPrice with { Amount = fits }, currency).Value.Amount);
        Assert.Equal(message, AssertRefused(EngagementEntries.FixedPrice with { Amount = tooPrecise }, "engagement.amount-too-precise", "Amount", currency).Message);
        AssertRefused(EngagementEntries.TimeWorked with { Rates = [new RateEntry(EngagementEntries.Developer, RateUnit.Hour, tooPrecise, EngagementEntries.FirstDay)] }, "engagement.amount-too-precise", "Rates[0].Amount", currency);
    }

    [Fact]
    public void From_RateFromADayOutsideTheContract_IsRefusedBesideTheDay()
    {
        AssertRefused(WithTheSecondRate(rate => rate with { EffectiveFrom = EngagementEntries.FirstDay.AddDays(-1) }), "engagement.rate-outside-the-contract", "Rates[1].EffectiveFrom");
        AssertRefused(WithTheSecondRate(rate => rate with { EffectiveFrom = EngagementEntries.LastDay.AddDays(1) }), "engagement.rate-outside-the-contract", "Rates[1].EffectiveFrom");
    }

    [Fact]
    public void From_RateOnTheLastDayOrAnyDayOfAContractWithoutAnEnd_IsKept()
    {
        var onTheLastDay = WithTheSecondRate(rate => rate with { EffectiveFrom = EngagementEntries.LastDay });
        var years = WithTheSecondRate(rate => rate with { EffectiveFrom = EngagementEntries.LastDay.AddYears(5) }) with { EndsOn = null };

        Assert.Equal(EngagementEntries.LastDay, EngagementTerms.From(onTheLastDay, Currency.Inr).Value.Rates[1].EffectiveFrom);
        Assert.Equal(EngagementEntries.LastDay.AddYears(5), EngagementTerms.From(years, Currency.Inr).Value.Rates[1].EffectiveFrom);
    }

    [Fact]
    public void From_TwoRatesOfOneDesignationFromOneDay_AreRefusedBesideTheDayOfTheSecond()
    {
        AssertRefused(WithTheSecondRate(rate => rate with { Unit = RateUnit.Day, EffectiveFrom = EngagementEntries.FirstDay }), "engagement.rate-twice", "Rates[1].EffectiveFrom");
    }

    [Fact]
    public void From_MilestoneWithoutAName_IsRefusedBesideItsName()
    {
        AssertRefused(WithTheSecondMilestone(milestone => milestone with { Name = " " }), "engagement.milestone-name-required", "Milestones[1].Name");
    }

    [Fact]
    public void From_DateOfAnOrderWithoutItsNumber_IsRefusedBesideTheNumber()
    {
        AssertRefused(EngagementEntries.FixedPrice with { OrderNumber = " " }, "engagement.order-number-required", "OrderNumber");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(EngagementTerms.MaxReminderDays + 1)]
    public void From_ReminderOutsideItsRange_IsRefusedBesideTheDays(int days)
    {
        AssertRefused(EngagementEntries.FixedPrice with { ReminderDays = days }, "engagement.reminder-days-out-of-range", "ReminderDays");
    }

    private static EngagementEntry WithTheSecondRate(Func<RateEntry, RateEntry> change) =>
        EngagementEntries.TimeWorked with { Rates = [EngagementEntries.TimeWorked.Rates[0], change(EngagementEntries.TimeWorked.Rates[1])] };

    private static EngagementEntry WithTheSecondMilestone(Func<MilestoneEntry, MilestoneEntry> change) =>
        EngagementEntries.InMilestones with { Milestones = [EngagementEntries.InMilestones.Milestones[0], change(EngagementEntries.InMilestones.Milestones[1])] };

    private static Error AssertRefused(EngagementEntry entry, string code, string member, Currency? currency = null)
    {
        var error = EngagementTerms.From(entry, currency ?? Currency.Inr).Error;

        Assert.NotNull(error);
        Assert.Equal((code, member), (error.Code, Assert.Single(error.Fields.Keys)));

        return error;
    }
}

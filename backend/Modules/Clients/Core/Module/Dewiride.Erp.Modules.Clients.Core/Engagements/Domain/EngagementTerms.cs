using Dewiride.Erp.BuildingBlocks.Kernel.Monetary;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Milestones;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Rates;
using Dewiride.Erp.Modules.Clients.Core.Shared.Domain;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Domain;

// What a person entered of a contract, tidied and complete for the way it is billed, with nothing that another way has. The
// Invoice Registration Portal takes at most 16 characters of a client's order number and at most twelve digits before the decimal
// point of a price.
internal sealed record EngagementTerms
{
    public const int NameMaxLength = 100;

    public const int OrderNumberMaxLength = 16;

    public const int MaxReminderDays = 365;

    public const decimal MaxAmount = 999_999_999_999.99m;

    private EngagementTerms()
    {
    }

    public required string Name { get; init; }

    public required DateOnly StartsOn { get; init; }

    public required DateOnly? EndsOn { get; init; }

    public required BillingMethod Billing { get; init; }

    public required Currency Currency { get; init; }

    public required Money? Amount { get; init; }

    public required IReadOnlyList<AgreedRate> Rates { get; init; }

    public required IReadOnlyList<AgreedMilestone> Milestones { get; init; }

    public required string? OrderNumber { get; init; }

    public required DateOnly? OrderDate { get; init; }

    public required Guid ResponsibleId { get; init; }

    public required int? ReminderDays { get; init; }

    public static Result<EngagementTerms> From(EngagementEntry entry, Currency currency)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (EnteredText.OneLine(entry.Name) is not { } name)
        {
            return EngagementErrors.NameRequired;
        }

        if (name.Length > NameMaxLength)
        {
            return EngagementErrors.NameTooLong;
        }

        if (entry.EndsOn < entry.StartsOn)
        {
            return EngagementErrors.EndsBeforeStart;
        }

        var amount = AmountOf(entry, currency);
        if (amount.IsFailure)
        {
            return amount.Error!;
        }

        var rates = RatesOf(entry, currency);
        if (rates.IsFailure)
        {
            return rates.Error!;
        }

        var milestones = MilestonesOf(entry, currency);
        if (milestones.IsFailure)
        {
            return milestones.Error!;
        }

        var orderNumber = EnteredText.OneLine(entry.OrderNumber);
        if (orderNumber is null && entry.OrderDate is not null)
        {
            return EngagementErrors.OrderNumberRequired;
        }

        if (orderNumber?.Length > OrderNumberMaxLength)
        {
            return EngagementErrors.OrderNumberTooLong;
        }

        if (entry.ReminderDays is < 0 or > MaxReminderDays)
        {
            return EngagementErrors.ReminderDaysOutOfRange;
        }

        return new EngagementTerms
        {
            Name = name,
            StartsOn = entry.StartsOn,
            EndsOn = entry.EndsOn,
            Billing = entry.Billing,
            Currency = currency,
            Amount = amount.Value,
            Rates = rates.Value,
            Milestones = milestones.Value,
            OrderNumber = orderNumber,
            OrderDate = entry.OrderDate,
            ResponsibleId = entry.ResponsibleId,
            ReminderDays = entry.ReminderDays,
        };
    }

    private static Result<Money?> AmountOf(EngagementEntry entry, Currency currency)
    {
        if (entry.Billing is BillingMethod.TimeWorked or BillingMethod.Milestones)
        {
            return entry.Amount is null ? (Money?)null : EngagementErrors.AmountNotOfBilling;
        }

        if (entry.Amount is not { } entered)
        {
            return entry.Billing == BillingMethod.FixedPrice ? EngagementErrors.PriceRequired : EngagementErrors.MonthlyAmountRequired;
        }

        var amount = MoneyOf(entered, currency, nameof(Engagement.Amount));

        return amount.IsFailure ? amount.Error! : (Money?)amount.Value;
    }

    private static Result<List<AgreedRate>> RatesOf(EngagementEntry entry, Currency currency)
    {
        if (entry.Billing != BillingMethod.TimeWorked)
        {
            return entry.Rates.Count == 0 ? new List<AgreedRate>() : EngagementErrors.RatesNotOfBilling;
        }

        if (entry.Rates.Count == 0)
        {
            return EngagementErrors.RatesRequired;
        }

        var rates = new List<AgreedRate>(entry.Rates.Count);
        for (var index = 0; index < entry.Rates.Count; index++)
        {
            var rate = entry.Rates[index];
            var amount = MoneyOf(rate.Amount, currency, EngagementErrors.AmountOfRate(index));
            if (amount.IsFailure)
            {
                return amount.Error!;
            }

            if (rate.EffectiveFrom < entry.StartsOn || rate.EffectiveFrom > entry.EndsOn)
            {
                return EngagementErrors.RateOutsideTheContract(index);
            }

            if (rates.Exists(earlier => earlier.DesignationId == rate.DesignationId && earlier.EffectiveFrom == rate.EffectiveFrom))
            {
                return EngagementErrors.RateTwice(index);
            }

            rates.Add(new AgreedRate(rate.DesignationId, rate.Unit, amount.Value, rate.EffectiveFrom));
        }

        return rates;
    }

    private static Result<List<AgreedMilestone>> MilestonesOf(EngagementEntry entry, Currency currency)
    {
        if (entry.Billing != BillingMethod.Milestones)
        {
            return entry.Milestones.Count == 0 ? new List<AgreedMilestone>() : EngagementErrors.MilestonesNotOfBilling;
        }

        if (entry.Milestones.Count == 0)
        {
            return EngagementErrors.MilestonesRequired;
        }

        var milestones = new List<AgreedMilestone>(entry.Milestones.Count);
        for (var index = 0; index < entry.Milestones.Count; index++)
        {
            var milestone = entry.Milestones[index];
            if (EnteredText.OneLine(milestone.Name) is not { } name)
            {
                return EngagementErrors.MilestoneNameRequired(index);
            }

            if (name.Length > NameMaxLength)
            {
                return EngagementErrors.MilestoneNameTooLong(index);
            }

            var amount = MoneyOf(milestone.Amount, currency, EngagementErrors.AmountOfMilestone(index));
            if (amount.IsFailure)
            {
                return amount.Error!;
            }

            milestones.Add(new AgreedMilestone(milestone.Id is { } id ? EngagementMilestoneId.From(id) : null, name, amount.Value, milestone.ExpectedOn));
        }

        return milestones;
    }

    private static Result<Money> MoneyOf(decimal amount, Currency currency, string member)
    {
        if (amount is <= 0 or > MaxAmount)
        {
            return EngagementErrors.AmountOutOfRange(member);
        }

        return decimal.Round(amount, currency.MinorUnits) == amount ? new Money(amount, currency) : EngagementErrors.AmountTooPrecise(member, currency);
    }
}

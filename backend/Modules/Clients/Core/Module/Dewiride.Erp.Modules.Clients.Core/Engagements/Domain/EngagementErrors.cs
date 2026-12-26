using System.Globalization;
using Dewiride.Erp.BuildingBlocks.Kernel.Monetary;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Milestones;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Rates;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Domain;

// A rate or a milestone is named by its place in what was entered, such as Rates[0].Amount.
internal static class EngagementErrors
{
    public const string VersionMember = "Version";

    public static readonly Error NameRequired = Field("engagement.name-required", nameof(Engagement.Name), "The name of the contract must not be empty.");

    public static readonly Error NameTooLong = Field("engagement.name-too-long", nameof(Engagement.Name), $"The name of the contract has at most {EngagementTerms.NameMaxLength} characters.");

    public static readonly Error EndsBeforeStart = Field("engagement.ends-before-start", nameof(Engagement.EndsOn), "The last day of the contract must not be before its first day.");

    public static readonly Error PriceRequired = Field("engagement.amount-required", nameof(Engagement.Amount), "A contract at a fixed price has the price.");

    public static readonly Error MonthlyAmountRequired = Field("engagement.amount-required", nameof(Engagement.Amount), "A contract billed by the month has the amount a month.");

    public static readonly Error AmountNotOfBilling = Field("engagement.amount-not-of-billing", nameof(Engagement.Amount), "Only a contract at a fixed price or billed by the month has an amount of its own.");

    public static readonly Error RatesRequired = Field("engagement.rates-required", nameof(Engagement.Rates), "A contract billed by the time worked has at least one rate.");

    public static readonly Error RatesNotOfBilling = Field("engagement.rates-not-of-billing", nameof(Engagement.Rates), "Only a contract billed by the time worked has rates.");

    public static readonly Error MilestonesRequired = Field("engagement.milestones-required", nameof(Engagement.Milestones), "A contract billed by milestones has at least one milestone.");

    public static readonly Error MilestonesNotOfBilling = Field("engagement.milestones-not-of-billing", nameof(Engagement.Milestones), "Only a contract billed by milestones has milestones.");

    public static readonly Error OrderNumberRequired = Field("engagement.order-number-required", nameof(Engagement.OrderNumber), "An order with a date has its number too.");

    public static readonly Error OrderNumberTooLong = Field("engagement.order-number-too-long", nameof(Engagement.OrderNumber), $"The client's order number has at most {EngagementTerms.OrderNumberMaxLength} characters, the most an e-invoice takes.");

    public static readonly Error ReminderDaysOutOfRange = Field("engagement.reminder-days-out-of-range", nameof(Engagement.ReminderDays), $"The reminder comes 0 to {EngagementTerms.MaxReminderDays} days before the last day.");

    public static readonly Error ResponsibleNotActive = Field("engagement.responsible-not-active", nameof(Engagement.ResponsibleId), "The person responsible cannot sign in to the ERP; choose somebody who can.");

    public static readonly Error VersionInvalid = Field("engagement.version-invalid", VersionMember, "The version is not one the API issued for a contract.");

    public static readonly Error NotFound = Error.NotFound("engagement.not-found", "This client has no contract with this id.");

    public static string AmountOfRate(int index) => Member(nameof(Engagement.Rates), index, nameof(EngagementRate.Amount));

    public static string AmountOfMilestone(int index) => Member(nameof(Engagement.Milestones), index, nameof(EngagementMilestone.Amount));

    public static Error AmountOutOfRange(string member) =>
        Field("engagement.amount-out-of-range", member, string.Create(CultureInfo.InvariantCulture, $"An amount is more than 0 and at most {EngagementTerms.MaxAmount:N2}."));

    public static Error AmountTooPrecise(string member, Currency currency) =>
        Field("engagement.amount-too-precise", member, currency.MinorUnits == 0 ? $"An amount in {currency} has no decimal places." : $"An amount in {currency} has at most {currency.MinorUnits} decimal places.");

    public static Error DesignationUnknown(int index) =>
        Field("engagement.designation-unknown", Member(nameof(Engagement.Rates), index, nameof(EngagementRate.DesignationId)), "The company has no such designation, or it was deleted; choose another one.");

    public static Error RateOutsideTheContract(int index) =>
        Field("engagement.rate-outside-the-contract", Member(nameof(Engagement.Rates), index, nameof(EngagementRate.EffectiveFrom)), "A rate starts on a day of the contract, neither before its first day nor after its last.");

    public static Error RateTwice(int index) =>
        Field("engagement.rate-twice", Member(nameof(Engagement.Rates), index, nameof(EngagementRate.EffectiveFrom)), "The designation already has a rate from this day.");

    public static Error MilestoneNameRequired(int index) =>
        Field("engagement.milestone-name-required", Member(nameof(Engagement.Milestones), index, nameof(EngagementMilestone.Name)), "The name of the milestone must not be empty.");

    public static Error MilestoneNameTooLong(int index) =>
        Field("engagement.milestone-name-too-long", Member(nameof(Engagement.Milestones), index, nameof(EngagementMilestone.Name)), $"The name of a milestone has at most {EngagementTerms.NameMaxLength} characters.");

    public static Error MilestoneUnknown(int index) =>
        Field("engagement.milestone-unknown", Member(nameof(Engagement.Milestones), index, nameof(EngagementMilestone.Id)), "The contract has no other milestone with this id.");

    private static string Member(string list, int index, string member) => string.Create(CultureInfo.InvariantCulture, $"{list}[{index}].{member}");

    private static Error Field(string code, string member, string message) =>
        Error.Validation(code, message, new Dictionary<string, string[]>(StringComparer.Ordinal) { [member] = [message] });
}

using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Engagements;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Application;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Endpoints.Requests;

public sealed record ChangeEngagementRequest(
    [property: Description("Name of the contract, such as Website rebuild.")]
    [property: Required]
    [property: StringLength(EngagementLimits.NameMaxLength)]
    string? Name,
    [property: Description("First day of the contract.")]
    [property: Required]
    DateOnly? StartsOn,
    [property: Description("Last day of the contract, not before its first; absent while no end is agreed.")]
    DateOnly? EndsOn,
    [property: Description("What the client pays for: timeWorked for the time worked, by the rate of each designation; fixedPrice for the whole work at one price; monthly for an amount a month; milestones for each milestone.")]
    [property: EnumDataType(typeof(EngagementBilling))]
    EngagementBilling Billing,
    [property: Description("The price of fixedPrice, or the amount a month of monthly, in the currency of the contract, more than 0, with at most the decimal places of the currency; absent for the other two.")]
    decimal? Amount,
    [property: Description("The rates of timeWorked, at least one; absent or empty for the others.")]
    [property: MaxLength(EngagementLimits.MaxRates)]
    [property: NoEmptyRows]
    IReadOnlyList<EngagementRateRequest>? Rates,
    [property: Description("The milestones of milestones, at least one; absent or empty for the others. A milestone the contract has and the change does not name is removed.")]
    [property: MaxLength(EngagementLimits.MaxMilestones)]
    [property: NoEmptyRows]
    IReadOnlyList<EngagementMilestoneRequest>? Milestones,
    [property: Description("Number of the client's order for the contract, of at most 16 characters, the most an e-invoice takes.")]
    [property: StringLength(EngagementLimits.OrderNumberMaxLength)]
    string? OrderNumber,
    [property: Description("Date of the client's order; only with its number.")]
    DateOnly? OrderDate,
    [property: Description("Identifier of the person of the ERP who is responsible for the contract, an active one unless the contract already names them.")]
    [property: Required]
    Guid? ResponsibleId,
    [property: Description("Days before the last day on which the person responsible gets an email about the end; absent for no email.")]
    [property: Range(0, EngagementLimits.MaxReminderDays)]
    int? ReminderDays,
    [property: Description("Version of the contract the change was made from, as the API last returned it.")]
    [property: Required]
    [property: StringLength(EngagementLimits.VersionMaxLength)]
    string? Version);

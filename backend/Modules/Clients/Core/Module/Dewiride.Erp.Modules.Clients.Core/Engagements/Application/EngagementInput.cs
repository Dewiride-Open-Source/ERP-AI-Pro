using Dewiride.Erp.Modules.Clients.Core.Contracts.Engagements;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Application;

internal sealed record EngagementInput(
    string? Name,
    DateOnly StartsOn,
    DateOnly? EndsOn,
    EngagementBilling Billing,
    decimal? Amount,
    IReadOnlyList<RateInput> Rates,
    IReadOnlyList<MilestoneInput> Milestones,
    string? OrderNumber,
    DateOnly? OrderDate,
    Guid ResponsibleId,
    int? ReminderDays)
{
    public EngagementEntry ToEntry() => new(
        Name,
        StartsOn,
        EndsOn,
        BillingMethods.ToMethod(Billing),
        Amount,
        [.. Rates.Select(rate => rate.ToEntry())],
        [.. Milestones.Select(milestone => milestone.ToEntry())],
        OrderNumber,
        OrderDate,
        ResponsibleId,
        ReminderDays);
}

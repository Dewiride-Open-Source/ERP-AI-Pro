using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Milestones;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Rates;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Domain;

internal sealed record EngagementEntry(
    string? Name,
    DateOnly StartsOn,
    DateOnly? EndsOn,
    BillingMethod Billing,
    decimal? Amount,
    IReadOnlyList<RateEntry> Rates,
    IReadOnlyList<MilestoneEntry> Milestones,
    string? OrderNumber,
    DateOnly? OrderDate,
    Guid ResponsibleId,
    int? ReminderDays);

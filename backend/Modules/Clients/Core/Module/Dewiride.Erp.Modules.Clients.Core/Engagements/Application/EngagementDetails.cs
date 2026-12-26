using Dewiride.Erp.Modules.Clients.Core.Contracts.Engagements;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Application;

internal sealed record EngagementDetails(
    Guid Id,
    string Name,
    DateOnly StartsOn,
    DateOnly? EndsOn,
    EngagementState State,
    EngagementBilling Billing,
    string Currency,
    decimal? Amount,
    IReadOnlyList<RateDetails> Rates,
    IReadOnlyList<MilestoneDetails> Milestones,
    string? OrderNumber,
    DateOnly? OrderDate,
    Guid ResponsibleId,
    string? ResponsibleName,
    bool ResponsibleActive,
    int? ReminderDays,
    string Version);

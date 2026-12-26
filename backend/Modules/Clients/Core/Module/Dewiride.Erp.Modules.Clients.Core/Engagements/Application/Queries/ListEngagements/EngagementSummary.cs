using Dewiride.Erp.Modules.Clients.Core.Contracts.Engagements;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Application.Queries.ListEngagements;

internal sealed record EngagementSummary(
    Guid Id,
    string Name,
    DateOnly StartsOn,
    DateOnly? EndsOn,
    EngagementState State,
    EngagementBilling Billing,
    string Currency,
    decimal? Amount,
    string? ResponsibleName);

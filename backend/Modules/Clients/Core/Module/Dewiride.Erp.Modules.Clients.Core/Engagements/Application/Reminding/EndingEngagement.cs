namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Application.Reminding;

internal sealed record EndingEngagement(
    Guid Id,
    string Name,
    DateOnly EndsOn,
    int ReminderDays,
    string? OrderNumber,
    DateOnly? OrderDate,
    Guid ResponsibleId,
    Guid ClientId,
    string ClientName);

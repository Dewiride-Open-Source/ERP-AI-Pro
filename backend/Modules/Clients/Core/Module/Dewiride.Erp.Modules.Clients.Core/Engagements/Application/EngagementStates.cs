using Dewiride.Erp.Modules.Clients.Core.Contracts.Engagements;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Application;

internal static class EngagementStates
{
    public static EngagementState Of(DateOnly startsOn, DateOnly? endsOn, DateOnly today) =>
        endsOn < today ? EngagementState.Ended
        : startsOn > today ? EngagementState.NotStarted
        : EngagementState.Running;
}

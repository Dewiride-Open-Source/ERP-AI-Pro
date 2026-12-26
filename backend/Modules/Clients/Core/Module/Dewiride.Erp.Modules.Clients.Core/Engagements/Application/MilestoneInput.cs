using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Milestones;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Application;

internal sealed record MilestoneInput(Guid? Id, string? Name, decimal Amount, DateOnly ExpectedOn)
{
    public MilestoneEntry ToEntry() => new(Id, Name, Amount, ExpectedOn);
}

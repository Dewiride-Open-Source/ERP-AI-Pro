using Dewiride.Erp.BuildingBlocks.Kernel.Monetary;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Milestones;

internal sealed record AgreedMilestone(EngagementMilestoneId? Id, string Name, Money Amount, DateOnly ExpectedOn);

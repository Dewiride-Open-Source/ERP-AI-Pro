using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Milestones;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Rates;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Domain;

internal sealed record LeftOutParts(IReadOnlyList<EngagementRate> Rates, IReadOnlyList<EngagementMilestone> Milestones);

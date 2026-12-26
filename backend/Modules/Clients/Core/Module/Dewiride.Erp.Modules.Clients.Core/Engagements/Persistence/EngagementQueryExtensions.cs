using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Persistence;

internal static class EngagementQueryExtensions
{
    // A contract has rates or milestones, never both, so reading the two lists in one query multiplies no rows.
    public static IQueryable<Engagement> WithRatesAndMilestones(this IQueryable<Engagement> engagements) =>
        engagements.Include(e => e.Rates).Include(e => e.Milestones).AsSingleQuery();
}

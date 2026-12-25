using Dewiride.Erp.BuildingBlocks.Approvals.Routing;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Approvals.Fakes;

internal sealed class ScriptedRouting(Func<ApprovalToRoute, IReadOnlyList<ApprovalStepPlan>> route) : IApprovalRouting
{
    public Task<IReadOnlyList<ApprovalStepPlan>> PlanAsync(ApprovalToRoute approval, CancellationToken cancellationToken) => Task.FromResult(route(approval));
}

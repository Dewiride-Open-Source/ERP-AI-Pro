using Dewiride.Erp.BuildingBlocks.Approvals.Routing;
using Dewiride.Erp.BuildingBlocks.Kernel.Access;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.Integration;

// A step that a kind gives to the asker's manager waits for Human resources instead, and a request without such a step goes where
// the routing this one replaces sends it.
internal sealed class HumanResourcesRouting(DeclaredStepsRouting declared) : IApprovalRouting
{
    public Task<IReadOnlyList<ApprovalStepPlan>> PlanAsync(ApprovalToRoute approval, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(approval);

        if (approval.Kind.Steps.All(step => step.Role is not null))
        {
            return declared.PlanAsync(approval, cancellationToken);
        }

        IReadOnlyList<ApprovalStepPlan> steps =
            [.. approval.Kind.Steps.Select(step => ApprovalStepPlan.ForRole(step, step.Role ?? ErpRole.Hr, approval.WorkingDaysToDecide))];

        return Task.FromResult(steps);
    }
}

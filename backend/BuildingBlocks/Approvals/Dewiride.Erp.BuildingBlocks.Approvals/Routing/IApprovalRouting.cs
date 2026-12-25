namespace Dewiride.Erp.BuildingBlocks.Approvals.Routing;

// Where a request goes: one plan per step, in the order the steps are decided, settled when the request is submitted, so the person
// who asks sees the whole route at once and each list is one query. A host routes by DeclaredStepsRouting unless one of its modules
// replaces it with ReplaceApprovalRouting. The routing only names who a step waits for: nobody decides a request they asked for or
// submitted whatever it answers, and a plan outside the limits of ApprovalPlanLimits is refused with nothing submitted. It runs
// inside the command that submits, before anything is saved, so a routing that reads the record finds it on the context of the
// module that keeps it and not yet in the database.
public interface IApprovalRouting
{
    Task<IReadOnlyList<ApprovalStepPlan>> PlanAsync(ApprovalToRoute approval, CancellationToken cancellationToken);
}

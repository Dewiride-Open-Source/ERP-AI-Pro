using Dewiride.Erp.BuildingBlocks.Approvals.Definitions;
using Dewiride.Erp.BuildingBlocks.Approvals.Domain;
using Dewiride.Erp.BuildingBlocks.Kernel.Access;

namespace Dewiride.Erp.BuildingBlocks.Approvals.Routing;

// Who one step of a request waits for, one person or every holder of a role, settled when the request is submitted, with the working
// days the step has, so a decision never reads the kind's setting again. The title and the rule are the definition's, whoever the
// step is sent to: a step that asks for a manager keeps that rule when a routing sends it to their deputy.
public sealed record ApprovalStepPlan
{
    private ApprovalStepPlan(ApprovalStepDefinition step, ApproverKind approverKind, Guid? approverId, ErpRole? approverRole, int workingDays)
    {
        Title = step.Title;
        Rule = step.Rule;
        ApproverKind = approverKind;
        ApproverId = approverId;
        ApproverRole = approverRole;
        WorkingDays = workingDays;
    }

    public string Title { get; }

    public ApprovalStepRule Rule { get; }

    public ApproverKind ApproverKind { get; }

    public Guid? ApproverId { get; }

    public ErpRole? ApproverRole { get; }

    public int WorkingDays { get; }

    public static ApprovalStepPlan ForPerson(ApprovalStepDefinition step, Guid person, int workingDays)
    {
        ArgumentNullException.ThrowIfNull(step);

        return new ApprovalStepPlan(step, ApproverKind.Person, person, null, workingDays);
    }

    public static ApprovalStepPlan ForRole(ApprovalStepDefinition step, ErpRole role, int workingDays)
    {
        ArgumentNullException.ThrowIfNull(step);

        return new ApprovalStepPlan(step, ApproverKind.Role, null, role, workingDays);
    }
}

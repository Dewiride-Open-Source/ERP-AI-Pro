using Dewiride.Erp.BuildingBlocks.Approvals.Domain;

namespace Dewiride.Erp.BuildingBlocks.Approvals.Deciding;

// Who may decide a request, whichever routing sent it where it waits: nobody decides a request they asked for or submitted,
// administrators included, whoever the waiting step waits for decides it, and a person who may decide any request decides one that
// waits for somebody else in that person's place.
internal static class DecisionRights
{
    public static bool IsOwn(ApprovalRequest request, Guid person)
    {
        ArgumentNullException.ThrowIfNull(request);

        return request.RequestedFor == person || request.CreatedBy == person;
    }

    public static bool WaitsFor(ApprovalStep step, ApprovalCaller caller)
    {
        ArgumentNullException.ThrowIfNull(step);
        ArgumentNullException.ThrowIfNull(caller);

        return step.State == ApprovalStepState.Waiting && step.ApproverKind switch
        {
            ApproverKind.Person => step.ApproverId == caller.ObjectId,
            _ => step.ApproverRole is { } role && caller.Roles.Contains(role),
        };
    }

    public static ApprovalEligibility EligibilityOf(ApprovalRequest request, ApprovalCaller caller)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(caller);

        if (IsOwn(request, caller.ObjectId))
        {
            return ApprovalEligibility.OwnRequest;
        }

        if (request.WaitingStep is not { } step)
        {
            return ApprovalEligibility.None;
        }

        if (WaitsFor(step, caller))
        {
            return ApprovalEligibility.Approver;
        }

        return caller.DecidesAny ? ApprovalEligibility.InPlaceOfApprover : ApprovalEligibility.None;
    }
}

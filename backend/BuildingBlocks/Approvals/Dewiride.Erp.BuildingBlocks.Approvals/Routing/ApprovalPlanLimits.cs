using Dewiride.Erp.BuildingBlocks.Application.Actors;
using Dewiride.Erp.BuildingBlocks.Approvals.Definitions;
using Dewiride.Erp.BuildingBlocks.Approvals.Domain;
using Dewiride.Erp.BuildingBlocks.Kernel.Access;

namespace Dewiride.Erp.BuildingBlocks.Approvals.Routing;

// What every plan keeps to, whichever routing answered it, because a step that waits for its own asker or for a role every person
// holds approves nothing. A plan outside these limits is a mistake in the routing's code rather than anything a person did, so it
// throws and the submission saves nothing.
internal static class ApprovalPlanLimits
{
    public static void EnsureKept(IReadOnlyList<ApprovalStepPlan>? steps, ApprovalToRoute approval, Type routing)
    {
        ArgumentNullException.ThrowIfNull(approval);
        ArgumentNullException.ThrowIfNull(routing);

        if (steps is null || steps.Count is 0 or > ApprovalKind.MaxSteps)
        {
            throw Refused(routing, approval, $"it has {steps?.Count ?? 0} steps, and a request has 1 to {ApprovalKind.MaxSteps}");
        }

        var titles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var step in steps)
        {
            if (step is null)
            {
                throw Refused(routing, approval, "it lists a step that is null");
            }

            if (string.IsNullOrWhiteSpace(step.Title) || step.Title.Length > ApprovalStepDefinition.TitleMaxLength)
            {
                throw Refused(routing, approval, $"every step needs a title of 1 to {ApprovalStepDefinition.TitleMaxLength} characters");
            }

            if (!titles.Add(step.Title))
            {
                throw Refused(routing, approval, $"more than one step is titled '{step.Title}'");
            }

            if (step.WorkingDays is < ApprovalKind.MinWorkingDays or > ApprovalKind.MaxWorkingDays)
            {
                throw Refused(routing, approval, $"the step '{step.Title}' has {step.WorkingDays} working days, and a step has {ApprovalKind.MinWorkingDays} to {ApprovalKind.MaxWorkingDays}");
            }

            if (WhyNobodyDecides(step, approval) is { } reason)
            {
                throw Refused(routing, approval, $"the step '{step.Title}' waits for {reason}");
            }
        }
    }

    private static string? WhyNobodyDecides(ApprovalStepPlan step, ApprovalToRoute approval) => step switch
    {
        { ApproverKind: ApproverKind.Role, ApproverRole: { } role } => role == ErpRole.Employee || !Enum.IsDefined(role) ? $"the role {role}; name {ErpRole.Finance}, {ErpRole.Hr}, {ErpRole.Manager} or {ErpRole.Administrator}" : null,
        { ApproverId: { } person } when person == Guid.Empty || person == ActorIds.System || person == ActorIds.Anonymous => "nobody; name a person by their Microsoft Entra object id",
        { ApproverId: { } person } when person == approval.RequestedFor => "the person the request is for, who never decides it",
        { ApproverId: { } person } when person == approval.SubmittedBy => "the person who submits it, who never decides it",
        _ => null,
    };

    private static InvalidOperationException Refused(Type routing, ApprovalToRoute approval, string reason) =>
        new($"{routing.Name} planned a request of {approval.Kind.Key} that cannot be submitted: {reason}.");
}

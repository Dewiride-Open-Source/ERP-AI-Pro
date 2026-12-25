using Dewiride.Erp.BuildingBlocks.Approvals.Domain;
using Dewiride.Erp.BuildingBlocks.Kernel.Access;
using Microsoft.Extensions.DependencyInjection;

namespace Dewiride.Erp.BuildingBlocks.Approvals.Routing;

// The routing of a host whose modules replace none, and what a replacement asks for the requests it leaves alone: every step goes
// where its kind declares it. A manager step goes to the first of the asker's managers on the day of submission, nearest first, who
// is active, has an account and neither asked for nor submitted the request, and to the administrators when nobody is left; a role
// step goes to every holder of its role, read from the roles a person holds when they decide, because a role can change while the
// step waits. The reporting lines are another module's, asked for only when a step goes to a manager, so a kind decided by roles
// alone is submitted whichever modules the host composes.
public sealed class DeclaredStepsRouting(IServiceProvider services) : IApprovalRouting
{
    public async Task<IReadOnlyList<ApprovalStepPlan>> PlanAsync(ApprovalToRoute approval, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(approval);

        IReadOnlyList<ReportingManager>? managers = null;
        var plans = new List<ApprovalStepPlan>(approval.Kind.Steps.Count);
        foreach (var step in approval.Kind.Steps)
        {
            if (step.Rule == ApprovalStepRule.Manager)
            {
                managers ??= await ReportingManagers().ManagersOfAsync(approval.RequestedFor, approval.SubmittedOn, cancellationToken).ConfigureAwait(false);
                var manager = managers.FirstOrDefault(candidate => candidate is { IsActive: true, ObjectId: { } id } && id != approval.RequestedFor && id != approval.SubmittedBy);
                plans.Add(manager?.ObjectId is { } approver
                    ? ApprovalStepPlan.ForPerson(step, approver, approval.WorkingDaysToDecide)
                    : ApprovalStepPlan.ForRole(step, ErpRole.Administrator, approval.WorkingDaysToDecide));
            }
            else
            {
                plans.Add(ApprovalStepPlan.ForRole(
                    step,
                    step.Role ?? throw new InvalidOperationException($"The step '{step.Title}' of {approval.Kind.Key} names no role."),
                    approval.WorkingDaysToDecide));
            }
        }

        return plans;
    }

    private IReportingManagers ReportingManagers() =>
        services.GetService<IReportingManagers>()
        ?? throw new InvalidOperationException($"No {nameof(IReportingManagers)} is registered, so a step decided by the asker's manager cannot be routed; the module that holds the people's reporting lines answers it.");
}

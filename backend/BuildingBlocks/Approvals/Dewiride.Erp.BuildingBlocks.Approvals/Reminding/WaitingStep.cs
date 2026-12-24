using Dewiride.Erp.BuildingBlocks.Approvals.Domain;
using Dewiride.Erp.BuildingBlocks.Approvals.Persistence;
using Dewiride.Erp.BuildingBlocks.Kernel.Access;
using Dewiride.Erp.BuildingBlocks.Kernel.Time;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.BuildingBlocks.Approvals.Reminding;

// A step that waits for a decision, with what an email says of its request. Its due time is the midnight in India that ends the
// last day to decide it.
internal sealed record WaitingStep
{
    public required ApprovalStepId Id { get; init; }

    public required ApprovalRequestId RequestId { get; init; }

    public required string Kind { get; init; }

    public required string SubjectType { get; init; }

    public required Guid SubjectId { get; init; }

    public required Guid RequestedFor { get; init; }

    public required Guid SubmittedBy { get; init; }

    public required string Title { get; init; }

    public required Guid? ApproverId { get; init; }

    public required ErpRole? ApproverRole { get; init; }

    public required DateTimeOffset DueAt { get; init; }

    public DateOnly LastDay => IndianStandardTime.IstDate(DueAt.AddTicks(-1));

    public static IQueryable<WaitingStep> In(ApprovalsDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return context.Steps
            .AsNoTracking()
            .Where(step => step.State == ApprovalStepState.Waiting)
            .Join(
                context.Requests,
                step => step.RequestId,
                request => request.Id,
                (step, request) => new WaitingStep
                {
                    Id = step.Id,
                    RequestId = request.Id,
                    Kind = request.Kind,
                    SubjectType = request.SubjectType,
                    SubjectId = request.SubjectId,
                    RequestedFor = request.RequestedFor,
                    SubmittedBy = request.CreatedBy,
                    Title = step.Title,
                    ApproverId = step.ApproverId,
                    ApproverRole = step.ApproverRole,
                    DueAt = step.DueAt!.Value,
                });
    }

    public bool IsOwnOf(Guid person) => RequestedFor == person || SubmittedBy == person;
}

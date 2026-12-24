using Dewiride.Erp.BuildingBlocks.Approvals.Definitions;
using Dewiride.Erp.BuildingBlocks.Approvals.Domain;
using Dewiride.Erp.BuildingBlocks.Approvals.Persistence;
using Dewiride.Erp.BuildingBlocks.Approvals.Reminding;
using Dewiride.Erp.BuildingBlocks.Kernel.Access;
using Dewiride.Erp.BuildingBlocks.Kernel.Time;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Approvals.Reminding;

// Steps of a bill's approval that wait for a decision until the end of a day in India.
internal static class WaitingSteps
{
    public const string SubjectType = "test.approvals.bills";

    public static readonly DateOnly LastDay = new(2026, 12, 30);

    private static readonly ApprovalKind Bills = new(
        "test.approvals.bills",
        "Bill approval",
        "A bill waits for approval before it is posted.",
        SubjectType,
        [ApprovalStepDefinition.HeldBy("Finance", ErpRole.Finance)],
        3);

    public static ApprovalKindCatalog Kinds { get; } = new([new ApprovalKindRegistration(Bills, typeof(ApprovalsDbContext), typeof(object))]);

    public static WaitingStep ForPerson(Guid approver, Guid? requestedFor = null, DateOnly? lastDay = null) => New("Manager", approver, role: null, requestedFor, lastDay);

    public static WaitingStep ForRole(ErpRole role, Guid? requestedFor = null, DateOnly? lastDay = null) => New("Finance", approver: null, role, requestedFor, lastDay);

    private static WaitingStep New(string title, Guid? approver, ErpRole? role, Guid? requestedFor, DateOnly? lastDay)
    {
        var asker = requestedFor ?? Guid.CreateVersion7();

        return new WaitingStep
        {
            Id = ApprovalStepId.Create(),
            RequestId = ApprovalRequestId.Create(),
            Kind = Bills.Key,
            SubjectType = SubjectType,
            SubjectId = Guid.CreateVersion7(),
            RequestedFor = asker,
            SubmittedBy = asker,
            Title = title,
            ApproverId = approver,
            ApproverRole = role,
            DueAt = IndianStandardTime.StartOfIstDay((lastDay ?? LastDay).AddDays(1)),
        };
    }
}

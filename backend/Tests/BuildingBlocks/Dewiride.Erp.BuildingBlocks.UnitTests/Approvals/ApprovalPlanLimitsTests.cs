using Dewiride.Erp.BuildingBlocks.Application.Actors;
using Dewiride.Erp.BuildingBlocks.Approvals.Definitions;
using Dewiride.Erp.BuildingBlocks.Approvals.Routing;
using Dewiride.Erp.BuildingBlocks.Kernel.Access;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Approvals;

public sealed class ApprovalPlanLimitsTests
{
    private static readonly Guid Asker = new("01999a03-0000-7000-8000-000000000001");

    private static readonly Guid Submitter = new("01999a03-0000-7000-8000-000000000002");

    private static readonly Guid Approver = new("01999a03-0000-7000-8000-000000000003");

    private static readonly ApprovalToRoute Approval = new(
        new ApprovalKind("test.approvals.claims", "Expense claim", "A claim waits for approval before it is paid.", "test.approvals.claims", [ApprovalStepDefinition.Manager("Manager")], 3),
        new Guid("01999a03-0000-7000-8000-000000000004"),
        Asker,
        Submitter,
        WorkingDaysToDecide: 3,
        new DateOnly(2026, 11, 27));

    [Fact]
    public void EnsureKept_FiveStepsForPeopleAndRoles_Passes()
    {
        ApprovalPlanLimits.EnsureKept(
            [Step("One", Approver), Step("Two", Approver, workingDays: 1), Step("Three", ErpRole.Finance), Step("Four", ErpRole.Manager, workingDays: 30), Step("Five", ErpRole.Administrator)],
            Approval,
            typeof(DeclaredStepsRouting));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void EnsureKept_ANumberOfStepsNoRequestHas_ThrowsNamingTheRoutingAndTheKind(int steps)
    {
        var refusal = Refusal([.. Enumerable.Range(1, steps).Select(step => Step($"Step {step}", Approver))]);

        Assert.StartsWith($"{nameof(DeclaredStepsRouting)} planned a request of test.approvals.claims that cannot be submitted: it has {steps} steps", refusal, StringComparison.Ordinal);
    }

    [Fact]
    public void EnsureKept_NoPlanOrANullStep_Throws()
    {
        Assert.Contains("it has 0 steps", Refusal(null), StringComparison.Ordinal);
        Assert.Contains("a step that is null", Refusal([null!]), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("A title of more than sixty characters, which no list has room for")]
    public void EnsureKept_ATitleNoStepCanHave_Throws(string title)
    {
        Assert.Contains("needs a title of 1 to 60 characters", Refusal([Step(title, Approver)]), StringComparison.Ordinal);
    }

    [Fact]
    public void EnsureKept_TwoStepsOfOneTitle_Throws()
    {
        Assert.Contains("more than one step is titled 'manager'", Refusal([Step("Manager", Approver), Step("manager", ErpRole.Finance)]), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(31)]
    public void EnsureKept_WorkingDaysNoStepHas_Throws(int workingDays)
    {
        Assert.Contains($"has {workingDays} working days", Refusal([Step("Manager", Approver, workingDays)]), StringComparison.Ordinal);
    }

    [Fact]
    public void EnsureKept_AStepThatWaitsForItsAskerItsSubmitterOrNobody_Throws()
    {
        Assert.Contains("the person the request is for", Refusal([Step("Manager", Asker)]), StringComparison.Ordinal);
        Assert.Contains("the person who submits it", Refusal([Step("Manager", Submitter)]), StringComparison.Ordinal);
        Assert.All([Guid.Empty, ActorIds.System, ActorIds.Anonymous], nobody => Assert.Contains("waits for nobody", Refusal([Step("Manager", nobody)]), StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(ErpRole.Employee)]
    [InlineData((ErpRole)99)]
    public void EnsureKept_ARoleThatApprovesNothing_Throws(ErpRole role)
    {
        Assert.Contains($"waits for the role {role}", Refusal([Step("Manager", role)]), StringComparison.Ordinal);
    }

    private static ApprovalStepPlan Step(string title, Guid person, int workingDays = 3) => ApprovalStepPlan.ForPerson(ApprovalStepDefinition.Manager(title), person, workingDays);

    private static ApprovalStepPlan Step(string title, ErpRole role, int workingDays = 3) => ApprovalStepPlan.ForRole(ApprovalStepDefinition.HeldBy(title, role), role, workingDays);

    private static string Refusal(IReadOnlyList<ApprovalStepPlan>? steps) =>
        Assert.Throws<InvalidOperationException>(() => ApprovalPlanLimits.EnsureKept(steps, Approval, typeof(DeclaredStepsRouting))).Message;
}

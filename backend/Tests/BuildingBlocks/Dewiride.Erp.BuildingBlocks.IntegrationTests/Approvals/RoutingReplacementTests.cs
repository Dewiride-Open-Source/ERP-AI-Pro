using Dewiride.Erp.BuildingBlocks.Approvals.Deciding;
using Dewiride.Erp.BuildingBlocks.Approvals.Domain;
using Dewiride.Erp.BuildingBlocks.Approvals.Routing;
using Dewiride.Erp.BuildingBlocks.Approvals.Submitting;
using Dewiride.Erp.BuildingBlocks.IntegrationTests.Approvals.Sample;
using Dewiride.Erp.BuildingBlocks.Kernel.Access;
using static Dewiride.Erp.BuildingBlocks.IntegrationTests.Approvals.ApprovalsDatabase;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Approvals;

public sealed class RoutingReplacementTests
{
    [Fact]
    public async Task SubmitAsync_ARoutingThatNamesAPerson_WaitsForThatPersonWhoDecidesIt()
    {
        var (asker, submitter, named) = (NewPerson(), NewPerson(), NewPerson());
        var routed = new List<ApprovalToRoute>();
        await using var database = await CreateAsync(route: approval =>
        {
            routed.Add(approval);

            return [ApprovalStepPlan.ForPerson(approval.Kind.Steps[0], named, approval.WorkingDaysToDecide + 1)];
        });

        var (claim, requestId) = await database.SubmittedClaimAsync(database.FinanceKind, asker, submitter);

        Assert.Equal([new ApprovalToRoute(database.FinanceKind, claim.Value, asker, submitter, KindWorkingDays, new DateOnly(2026, 11, 27))], routed);
        var step = Assert.Single((await database.RequestAsync(requestId)).Steps);
        Assert.Equal(("Finance", ApprovalStepRule.Role, ApproverKind.Person, (Guid?)named, (ErpRole?)null, KindWorkingDays + 1), (step.Title, step.Rule, step.ApproverKind, step.ApproverId, step.ApproverRole, step.WorkingDays));
        Assert.True((await database.DecideAsync(requestId, ApprovalDecision.Approve, Caller(named))).IsSuccess);
        Assert.Equal(SampleClaimState.Approved, (await database.ClaimAsync(claim)).State);
    }

    [Fact]
    public async Task DecideAsync_ARequestTheRoutingSentToARoleItsAskerHolds_IsRefusedToTheAsker()
    {
        await using var database = await CreateAsync(route: approval => [ApprovalStepPlan.ForRole(approval.Kind.Steps[0], ErpRole.Hr, approval.WorkingDaysToDecide)]);
        var (asker, colleague) = (NewPerson(), NewPerson());
        var (_, requestId) = await database.SubmittedClaimAsync(database.ManagerKind, asker);

        var own = await database.DecideAsync(requestId, ApprovalDecision.Approve, Caller(asker, ErpRole.Hr));
        var others = await database.DecideAsync(requestId, ApprovalDecision.Approve, Caller(colleague, ErpRole.Hr));

        Assert.Equal("approval.own-request", own.Error!.Code);
        Assert.True(others.IsSuccess);
    }

    [Fact]
    public async Task SubmitAsync_ARoutingThatSendsTheRequestToItsAsker_ThrowsAndSavesNothing()
    {
        await using var database = await CreateAsync(route: approval => [ApprovalStepPlan.ForPerson(approval.Kind.Steps[0], approval.RequestedFor, approval.WorkingDaysToDecide)]);
        var asker = NewPerson();
        var claim = SampleClaimId.Create();

        await Assert.ThrowsAsync<InvalidOperationException>(() => database.RunUnitAsync<ApprovalSubmitted>(asker, (context, approvals, token) =>
        {
            context.Claims.Add(SampleClaim.Draft(claim, "Hotel in Pune", asker, receiptAttached: true));

            return approvals.SubmitAsync(context, database.FinanceKind.Key, claim.Value, asker, token);
        }));

        Assert.Empty(await database.RequestsOfAsync(claim.Value));
        Assert.Null(await database.FindClaimAsync(claim));
    }
}

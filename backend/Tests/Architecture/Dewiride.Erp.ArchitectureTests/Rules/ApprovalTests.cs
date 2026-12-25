using Dewiride.Erp.ArchitectureRules.Rules;
using Dewiride.Erp.ArchitectureTests.Rules.Probes.Approvals;
using Dewiride.Erp.ArchitectureTests.Rules.Probes.Approvals.Integration;
using Dewiride.Erp.ArchitectureTests.Rules.Probes.Persistence;
using Dewiride.Erp.BuildingBlocks.Approvals.Definitions;
using Dewiride.Erp.BuildingBlocks.Approvals.Outcomes;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Dewiride.Erp.ArchitectureTests.Rules;

// No product module declares a kind yet, so every rule of a kind also runs over the probes of Rules/Probes/Approvals, where it must
// accept the probe that keeps it and refuse each that breaks it.
public sealed class ApprovalTests(CommunityScope scope) : ApprovalRules(scope), IClassFixture<CommunityScope>
{
    [Fact]
    public void KindProblems_ProbeKinds_AcceptTheKindThatKeepsTheRulesAndRefuseEachThatBreaksOne()
    {
        using var approving = new ProbeContexts.Approving();
        using var recording = new ProbeContexts.Recording();
        IModel? ModelOf(Type context) => context == typeof(ProbeContexts.Approving) ? approving.Model : context == typeof(ProbeContexts.Recording) ? recording.Model : null;
        List<string> ProblemsOf(ApprovalKind kind, Type context, Type handler) => KindProblems([new ApprovalKindRegistration(kind, context, handler)], _ => ProbeApprovals.PermissionPrefix, _ => typeof(ProbeContexts.Approving), ModelOf);

        Assert.Empty(ProblemsOf(ProbeApprovals.Keeping, typeof(ProbeContexts.Approving), typeof(ProbeOutcomes.ClaimOutcomes)));
        Assert.Contains(ProblemsOf(ProbeApprovals.Stray, typeof(ProbeContexts.Approving), typeof(ProbeOutcomes.ClaimOutcomes)), problem => problem.Contains("outside its module's prefix", StringComparison.Ordinal));
        Assert.Contains(ProblemsOf(ProbeApprovals.Rambling, typeof(ProbeContexts.Approving), typeof(ProbeOutcomes.ClaimOutcomes)), problem => problem.Contains("not described in one sentence", StringComparison.Ordinal));
        Assert.Contains(ProblemsOf(ProbeApprovals.Unrecorded, typeof(ProbeContexts.Approving), typeof(ProbeOutcomes.ClaimOutcomes)), problem => problem.Contains("which its module records as no type", StringComparison.Ordinal));
        Assert.Contains(ProblemsOf(ProbeApprovals.Keeping, typeof(ProbeContexts.Recording), typeof(ProbeOutcomes.ClaimOutcomes)), problem => problem.Contains("not in the context its module owns", StringComparison.Ordinal));
        Assert.Contains(ProblemsOf(ProbeApprovals.Keeping, typeof(ProbeContexts.Recording), typeof(ProbeOutcomes.ClaimOutcomes)), problem => problem.Contains("maps no approvals", StringComparison.Ordinal));
        Assert.Contains(ProblemsOf(ProbeApprovals.Keeping, typeof(ProbeContexts.Approving), typeof(ProbeOutcomes.OpenClaimOutcomes)), problem => problem.Contains("not a sealed class of an Integration namespace", StringComparison.Ordinal));
        Assert.Contains(ProblemsOf(ProbeApprovals.Keeping, typeof(ProbeContexts.Approving), typeof(MisplacedOutcomes)), problem => problem.Contains("not a sealed class of an Integration namespace", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ActivationProblems_ProbeHandlers_AcceptAHandlerTheHostCanBuildAndRefuseOneItCannot()
    {
        Assert.Empty(await ActivationProblemsAsync([typeof(ProbeOutcomes.ClaimOutcomes)]));
        Assert.Contains(typeof(ProbeOutcomes.LedgerClaimOutcomes).FullName!, Assert.Single(await ActivationProblemsAsync([typeof(ProbeOutcomes.LedgerClaimOutcomes)])), StringComparison.Ordinal);
    }

    public sealed class MisplacedOutcomes : IApprovalOutcomeHandler
    {
        public Task<Result> HandleAsync(ApprovalOutcome outcome, CancellationToken cancellationToken) => Task.FromResult(Result.Success());
    }
}

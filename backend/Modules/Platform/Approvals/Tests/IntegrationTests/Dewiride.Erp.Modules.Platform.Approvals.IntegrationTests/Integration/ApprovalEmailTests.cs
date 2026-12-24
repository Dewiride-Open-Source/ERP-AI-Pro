using Dewiride.Erp.Modules.Platform.Approvals.IntegrationTests.Shared;
using Dewiride.Erp.Testing.Approvals;
using Dewiride.Erp.Testing.Graph;

namespace Dewiride.Erp.Modules.Platform.Approvals.IntegrationTests.Integration;

// The whole way from a request to the mailbox of the person it waits for.
public sealed class ApprovalEmailTests(ApprovalsHost host) : IClassFixture<ApprovalsHost>
{
    [Fact]
    public async Task SubmitAsync_RequestThatWaitsForAManager_ReachesTheirWorkEmailWithALinkToIt()
    {
        using var asker = await host.SignInAsync("Asha Rao");
        using var manager = await host.SignInAsync("Ravi Kumar");
        await host.ReportsToAsync(asker, manager);
        var kind = TestApprovalKinds.Manager(1);
        var request = await host.SubmitAsync(kind, asker);

        await new ApprovalEmailDriver(host.Factory.Services).NotifyAsync(request, TestContext.Current.CancellationToken);

        var email = Assert.Single(host.Factory.Services.GetRequiredService<TestMailbox>().Sent, sent => sent.Recipients.Any(recipient => recipient.Address == manager.WorkEmail));
        Assert.Equal($"Approval needed: {kind.Title}", email.Subject);
        Assert.Contains("Asha Rao", email.Html, StringComparison.Ordinal);
        Assert.Contains($"/platform/approvals/requests/{request}", email.Html, StringComparison.Ordinal);
    }
}

using System.Net;
using System.Text.Json.Nodes;
using Dewiride.Erp.BuildingBlocks.Approvals.Definitions;
using Dewiride.Erp.Extension.Testing;
using Dewiride.Erp.Testing.Approvals;
using Dewiride.Erp.Testing.Authentication;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.IntegrationTests.Composition;

public sealed class ReplacedApprovalRoutingTests(ReplacedApprovalRoutingTests.Fixture fixture) : IClassFixture<ReplacedApprovalRoutingTests.Fixture>
{
    [Fact]
    public async Task Submit_AStepOfTheAskersManager_WaitsForHumanResources()
    {
        Assert.Equal(["hr", "finance"], await ApproversOfAsync(TestApprovalKinds.Chain(1)));
    }

    [Fact]
    public async Task Submit_StepsOfRolesAlone_GoWhereTheirKindDeclaresThem()
    {
        Assert.Equal(["finance"], await ApproversOfAsync(TestApprovalKinds.Finance(1)));
    }

    private async Task<string[]> ApproversOfAsync(ApprovalKind kind)
    {
        var submitted = await ApprovalRequestSeeder.SubmitAsync(fixture.Factory.Services, new ApprovalRequestSeed(kind.Key, Guid.CreateVersion7()), TestContext.Current.CancellationToken);
        Assert.True(submitted.IsSuccess);
        var requestId = Assert.NotNull(submitted.Value.RequestId);

        using var client = fixture.Factory.CreateClient().AsUser(TestUsers.Administrator);
        using var response = await client.GetAsync(new Uri($"/api/platform/approvals/requests/{requestId.Value}", UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var request = await response.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken);

        return [.. request!["steps"]!.AsArray().Select(step => step!["approverRole"]!.GetValue<string>())];
    }

    public sealed class Fixture : IAsyncDisposable
    {
        public ExtensionApiFactory Factory { get; } = new ExtensionApiFactory().WithTestServices(TestApprovalKinds.Register);

        public ValueTask DisposeAsync() => Factory.DisposeAsync();
    }
}

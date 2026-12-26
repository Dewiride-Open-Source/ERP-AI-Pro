using System.Net;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;

public sealed class CoreFeatureGateTests(CoreFeatureGateTests.Fixture fixture) : IClassFixture<CoreFeatureGateTests.Fixture>
{
    private const string FeatureDisabled = "feature.disabled";

    [Theory]
    [InlineData("GET", "")]
    [InlineData("GET", "/{id}")]
    [InlineData("POST", "")]
    [InlineData("PUT", "/{id}")]
    [InlineData("PUT", "/{id}/status")]
    [InlineData("DELETE", "/{id}")]
    [InlineData("GET", "/{id}/contacts")]
    [InlineData("GET", "/{id}/contacts/{id}")]
    [InlineData("POST", "/{id}/contacts")]
    [InlineData("PUT", "/{id}/contacts/{id}")]
    [InlineData("DELETE", "/{id}/contacts/{id}")]
    [InlineData("GET", "/{id}/engagements")]
    [InlineData("GET", "/{id}/engagements/{id}")]
    [InlineData("POST", "/{id}/engagements")]
    [InlineData("PUT", "/{id}/engagements/{id}")]
    [InlineData("DELETE", "/{id}/engagements/{id}")]
    public async Task Request_ModuleDisabled_AnswersFeatureDisabled(string method, string suffix)
    {
        using var client = fixture.Factory.CreateClient().AsUser(TestUsers.Administrator);
        using var request = new HttpRequestMessage(new HttpMethod(method), ClientsApi.Path(suffix.Replace("{id}", Guid.CreateVersion7().ToString(), StringComparison.Ordinal)));

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        var problem = await ClientsApi.AssertProblemAsync(response, HttpStatusCode.NotFound, FeatureDisabled);
        Assert.Contains(CoreModule.FeatureFlag, problem.Detail, StringComparison.Ordinal);
    }

    public sealed class Fixture : IAsyncDisposable
    {
        public ErpApiFactory Factory { get; } = new ErpApiFactory().WithFeature(CoreModule.FeatureFlag, enabled: false);

        public ValueTask DisposeAsync() => Factory.DisposeAsync();
    }
}

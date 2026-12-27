using System.Net;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;

public sealed class CoreFeatureGateTests(CoreFeatureGateTests.Fixture fixture) : IClassFixture<CoreFeatureGateTests.Fixture>
{
    private const string FeatureDisabled = "feature.disabled";

    private const string ModuleRoute = "/api/clients/core";

    [Theory]
    [InlineData("GET", "/clients")]
    [InlineData("GET", "/clients/{id}")]
    [InlineData("POST", "/clients")]
    [InlineData("POST", "/clients/imports")]
    [InlineData("POST", "/clients/imports/check")]
    [InlineData("PUT", "/clients/{id}")]
    [InlineData("PUT", "/clients/{id}/status")]
    [InlineData("PUT", "/clients/{id}/tax-deduction")]
    [InlineData("GET", "/clients/{id}/taxes")]
    [InlineData("DELETE", "/clients/{id}")]
    [InlineData("GET", "/clients/{id}/contacts")]
    [InlineData("GET", "/clients/{id}/contacts/{id}")]
    [InlineData("POST", "/clients/{id}/contacts")]
    [InlineData("PUT", "/clients/{id}/contacts/{id}")]
    [InlineData("DELETE", "/clients/{id}/contacts/{id}")]
    [InlineData("GET", "/clients/{id}/engagements")]
    [InlineData("GET", "/clients/{id}/engagements/{id}")]
    [InlineData("POST", "/clients/{id}/engagements")]
    [InlineData("PUT", "/clients/{id}/engagements/{id}")]
    [InlineData("DELETE", "/clients/{id}/engagements/{id}")]
    [InlineData("GET", "/tax-deductions")]
    public async Task Request_ModuleDisabled_AnswersFeatureDisabled(string method, string path)
    {
        using var client = fixture.Factory.CreateClient().AsUser(TestUsers.Administrator);
        using var request = new HttpRequestMessage(new HttpMethod(method), new Uri(ModuleRoute + path.Replace("{id}", Guid.CreateVersion7().ToString(), StringComparison.Ordinal), UriKind.Relative));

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

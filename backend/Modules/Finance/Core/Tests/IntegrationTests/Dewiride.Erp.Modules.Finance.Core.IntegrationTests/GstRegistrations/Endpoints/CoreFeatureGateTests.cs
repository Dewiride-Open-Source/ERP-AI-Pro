using System.Net;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;

namespace Dewiride.Erp.Modules.Finance.Core.IntegrationTests.GstRegistrations.Endpoints;

public sealed class CoreFeatureGateTests(CoreFeatureGateTests.Fixture fixture) : IClassFixture<CoreFeatureGateTests.Fixture>
{
    private const string FeatureDisabled = "feature.disabled";

    [Theory]
    [InlineData("GET", "")]
    [InlineData("POST", "")]
    [InlineData("PUT", "")]
    [InlineData("POST", "/letters-of-undertaking")]
    [InlineData("PUT", "/letters-of-undertaking/2026-27")]
    [InlineData("DELETE", "/letters-of-undertaking/2026-27")]
    public async Task Request_ModuleDisabled_AnswersFeatureDisabled(string method, string suffix)
    {
        using var client = fixture.Factory.CreateClient().AsUser(TestUsers.Administrator);
        using var request = new HttpRequestMessage(new HttpMethod(method), GstRegistrationApi.Path(suffix));

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        var problem = await GstRegistrationApi.AssertProblemAsync(response, HttpStatusCode.NotFound, FeatureDisabled);
        Assert.Contains(CoreModule.FeatureFlag, problem.Detail, StringComparison.Ordinal);
    }

    public sealed class Fixture : IAsyncDisposable
    {
        public ErpApiFactory Factory { get; } = new ErpApiFactory().WithFeature(CoreModule.FeatureFlag, enabled: false);

        public ValueTask DisposeAsync() => Factory.DisposeAsync();
    }
}

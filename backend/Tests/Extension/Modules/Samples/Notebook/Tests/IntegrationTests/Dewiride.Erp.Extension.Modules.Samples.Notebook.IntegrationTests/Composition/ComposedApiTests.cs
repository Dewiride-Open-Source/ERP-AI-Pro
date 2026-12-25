using System.Net;
using System.Text.Json.Nodes;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Contracts;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.IntegrationTests.Notes.Endpoints;
using Dewiride.Erp.Extension.Testing;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;
using Microsoft.Extensions.Logging.Testing;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.IntegrationTests.Composition;

public sealed class ComposedApiTests(ExtensionApiFactory composed, ErpApiFactory community) : IClassFixture<ExtensionApiFactory>, IClassFixture<ErpApiFactory>
{
    private static readonly string[] OwnRoutes = [$"GET {NotesApi.Route}", $"GET {NotesApi.Route}/{{id:guid}}", $"POST {NotesApi.Route}"];

    [Fact]
    public void Routes_OfTheProgram_AreTheCommunitysAndItsOwnModules()
    {
        var communityRoutes = RoutesOf(community.Services);
        var composedRoutes = RoutesOf(composed.Services);

        Assert.Empty(communityRoutes.Except(composedRoutes));
        Assert.Equal(OwnRoutes, composedRoutes.Except(communityRoutes).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Features_OfTheProgram_NameTheFlagOfItsOwnModule()
    {
        var features = await GetAsync("/api/platform/features");

        var own = Assert.Single(features["features"]!.AsArray(), feature => feature!["name"]!.GetValue<string>() == NotebookModule.FeatureFlag);
        Assert.True(own!["enabled"]!.GetValue<bool>());
    }

    [Fact]
    public async Task PermissionCatalogue_OfTheProgram_DescribesThePermissionsOfItsOwnModule()
    {
        var catalogue = await GetAsync("/api/identity/users/permissions");

        var own = catalogue["permissions"]!.AsArray()
            .Where(permission => permission!["name"]!.GetValue<string>().StartsWith("samples.", StringComparison.Ordinal))
            .ToDictionary(permission => permission!["name"]!.GetValue<string>(), permission => permission!["description"]!.GetValue<string>(), StringComparer.Ordinal);
        Assert.Equal(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [NotebookPermissions.ReadNotes] = "Read the notes of everyone.",
            [NotebookPermissions.CreateNotes] = "Write a note.",
        }, own);
    }

    [Fact]
    public async Task Get_WithAQuery_WritesNoLogRecordCarryingItsValue()
    {
        using var logged = composed.WithWebHostBuilder(builder => builder.ConfigureServices(services => services.AddFakeLogging()));
        using var client = logged.CreateClient().AsUser(TestUsers.Administrator);
        var word = Guid.CreateVersion7().ToString("N");

        using var response = await client.GetAsync(NotesApi.Path($"?filter={NotesApi.Filter($"name:contains:{word}")}"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var records = logged.Services.GetRequiredService<FakeLogCollector>().GetSnapshot();
        Assert.NotEmpty(records);
        Assert.DoesNotContain(records, record => record.Message.Contains(word, StringComparison.Ordinal));
    }

    private static HashSet<string> RoutesOf(IServiceProvider services) =>
        services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .SelectMany(endpoint => (endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["*"]).Select(method => $"{method} {endpoint.RoutePattern.RawText?.TrimEnd('/')}"))
            .ToHashSet(StringComparer.Ordinal);

    private async Task<JsonNode> GetAsync(string path)
    {
        using var client = composed.CreateClient().AsUser(TestUsers.Administrator);
        using var response = await client.GetAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var answer = await response.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken);
        Assert.NotNull(answer);

        return answer;
    }
}

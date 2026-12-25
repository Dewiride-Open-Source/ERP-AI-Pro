using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using Dewiride.Erp.Extension.Host.Api;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Contracts;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.IntegrationTests.Notes.Endpoints;
using Dewiride.Erp.Extension.Testing;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging.Testing;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.IntegrationTests.Composition;

public sealed class ComposedApiTests(ExtensionApiFactory composed, ErpApiFactory community) : IClassFixture<ExtensionApiFactory>, IClassFixture<ErpApiFactory>
{
    private const string AttachmentsPath = "/api/platform/attachments";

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
        using var logged = WithFakeLogging();
        using var client = logged.CreateClient().AsUser(TestUsers.Administrator);
        var word = Guid.CreateVersion7().ToString("N");

        using var response = await client.GetAsync(NotesApi.Path($"?filter={NotesApi.Filter($"name:contains:{word}")}"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertNoLogRecordCarries(logged, word);
    }

    [Fact]
    public async Task Get_AttachmentContent_WritesNoLogRecordCarryingTheFileNameOrTheLinkToken()
    {
        using var logged = WithFakeLogging();
        using var client = logged.CreateClient().AsUser(TestUsers.Administrator);
        var word = Guid.CreateVersion7().ToString("N");
        using var form = new MultipartFormDataContent { { new StringContent(word, MediaTypeHeaderValue.Parse("text/plain")), "file", $"{word}.txt" } };
        using var upload = await client.PostAsync(new Uri(AttachmentsPath, UriKind.Relative), form, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        using var link = await client.PostAsync(new Uri($"{upload.Headers.Location}/download-links", UriKind.Relative), content: null, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, link.StatusCode);
        var url = (await NotesApi.ReadAsync<JsonNode>(link))["url"]!.GetValue<string>();
        var token = QueryHelpers.ParseQuery(new Uri(client.BaseAddress!, url).Query)["link"].ToString();
        Assert.False(string.IsNullOrEmpty(token));

        using var download = await client.GetAsync(new Uri(url, UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal($"{word}.txt", download.Content.Headers.ContentDisposition?.FileNameStar);
        AssertNoLogRecordCarries(logged, word);
        AssertNoLogRecordCarries(logged, token);
    }

    [Fact]
    public async Task Get_SignInOfASignedInPerson_WritesNoLogRecordCarryingTheAddressToReturnTo()
    {
        using var logged = WithFakeLogging();
        using var client = logged.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }).AsUser(TestUsers.Administrator);
        var word = Guid.CreateVersion7().ToString("N");
        var returnUrl = $"/samples/notebook/notes?name={word}";

        using var response = await client.GetAsync(new Uri($"/api/auth/login?returnUrl={Uri.EscapeDataString(returnUrl)}", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(returnUrl, response.Headers.Location?.OriginalString);
        AssertNoLogRecordCarries(logged, word);
    }

    private static void AssertNoLogRecordCarries(WebApplicationFactory<ExtensionApi> logged, string value)
    {
        var records = logged.Services.GetRequiredService<FakeLogCollector>().GetSnapshot();
        Assert.Contains(records, record => record.Level == LogLevel.Trace);
        Assert.DoesNotContain(records, record => TextsOf(record).Any(text => text?.Contains(value, StringComparison.Ordinal) ?? false));
    }

    private static IEnumerable<string?> TextsOf(FakeLogRecord record) =>
        [record.Message, record.Exception?.ToString(), .. (record.StructuredState ?? []).Select(attribute => attribute.Value), .. record.Scopes.SelectMany(ValuesOf)];

    private static IEnumerable<string?> ValuesOf(object? scope) =>
        scope is IEnumerable<KeyValuePair<string, object?>> values ? values.Select(value => value.Value?.ToString()) : [scope?.ToString()];

    private static HashSet<string> RoutesOf(IServiceProvider services) =>
        services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .SelectMany(endpoint => (endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["*"]).Select(method => $"{method} {endpoint.RoutePattern.RawText?.TrimEnd('/')}"))
            .ToHashSet(StringComparer.Ordinal);

    private WebApplicationFactory<ExtensionApi> WithFakeLogging() =>
        composed.WithWebHostBuilder(builder => builder
            .UseSetting("Logging:LogLevel:Default", nameof(LogLevel.Trace))
            .ConfigureServices(services => services.AddLogging(logging => logging.ClearProviders().AddFakeLogging())));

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

using System.Text.Json.Nodes;
using Dewiride.Erp.Extension.Testing;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.OpenApi;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.IntegrationTests.Composition;

// The document of a program that composes more modules is what its web app's API client is generated from, so asked to refresh the
// documents, this test writes it where scripts/api-client/generate.ts reads it for the test web app; it is never committed.
public sealed class ComposedDocumentTests(ExtensionApiFactory composed, ErpApiFactory community) : IClassFixture<ExtensionApiFactory>, IClassFixture<ErpApiFactory>
{
    private const string PermissionSchema = "Permission";

    private static readonly string DocumentPath = RepositoryPaths.Combine("backend", "artifacts", "openapi", "extension.json");

    private static readonly string[] OwnPaths = ["/api/samples/notebook/notes", "/api/samples/notebook/notes/{id}"];

    private static readonly string[] OwnPermissions = ["samples.notebook.notes.create", "samples.notebook.notes.read"];

    private static readonly string[] OwnSchemas = ["CreateNoteRequest", "NoteResponse", "PagedResponseOfNoteResponse"];

    [Fact]
    public async Task Document_OfTheProgram_DescribesTheCommunitysModulesAsTheCommunityDoes()
    {
        var expected = await DocumentAsync(community.Services);
        var actual = await DocumentAsync(composed.Services);
        if (OpenApiSnapshot.UpdateRequested)
        {
            await OpenApiSnapshot.WriteAsync(DocumentPath, actual.ToJsonString(), TestContext.Current.CancellationToken);
        }

        AssertHolds(expected["paths"]!.AsObject(), actual["paths"]!.AsObject(), OwnPaths);
        AssertHolds(SchemasOf(expected), SchemasOf(actual), OwnSchemas);
        Assert.Equal(PermissionsOf(expected).Concat(OwnPermissions).Order(StringComparer.Ordinal), PermissionsOf(actual).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Document_OfTheProgram_TakesTheDescriptionsOfItsOwnModuleFromItsCode()
    {
        var document = await DocumentAsync(composed.Services);

        var list = document["paths"]![OwnPaths[0]]!["get"]!;
        Assert.Equal("Samples.Notebook.ListNotes", TextOf(list["operationId"]));
        Assert.Equal("Lists the notes, by name unless the caller sorts them.", TextOf(list["summary"]));
        Assert.Equal("Name of the note; spaces at either end are left out.", TextOf(SchemasOf(document)["CreateNoteRequest"]!["properties"]!["name"]!["description"]));
    }

    private static async Task<JsonObject> DocumentAsync(IServiceProvider services)
    {
        var document = await OpenApiSnapshot.SerializeAsync(services, TestContext.Current.CancellationToken);

        return JsonNode.Parse(document)!.AsObject();
    }

    private static void AssertHolds(JsonObject expected, JsonObject actual, string[] own)
    {
        Assert.NotEmpty(expected);
        foreach (var (name, described) in expected.Where(entry => entry.Key != PermissionSchema))
        {
            Assert.True(JsonNode.DeepEquals(described, actual[name]), $"'{name}' is described otherwise than by the Community's program: {actual[name]?.ToJsonString()}");
        }

        Assert.Equal(own, actual.Select(entry => entry.Key).Except(expected.Select(entry => entry.Key)).Order(StringComparer.Ordinal));
    }

    private static JsonObject SchemasOf(JsonObject document) => document["components"]!["schemas"]!.AsObject();

    private static IEnumerable<string> PermissionsOf(JsonObject document) =>
        SchemasOf(document)[PermissionSchema]!["enum"]!.AsArray().Select(name => name!.GetValue<string>());

    private static string? TextOf(JsonNode? node) => node?.GetValue<string>();
}

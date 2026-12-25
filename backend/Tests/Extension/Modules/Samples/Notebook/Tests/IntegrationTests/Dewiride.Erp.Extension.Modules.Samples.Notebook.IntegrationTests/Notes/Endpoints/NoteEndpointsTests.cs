using System.Net;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Contracts;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Application;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Endpoints.Responses;
using Dewiride.Erp.Extension.Testing;
using Dewiride.Erp.Testing.Authentication;
using Dewiride.Erp.Testing.Authorization;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.IntegrationTests.Notes.Endpoints;

public sealed class NoteEndpointsTests(ExtensionApiFactory factory) : IClassFixture<ExtensionApiFactory>
{
    [Theory]
    [InlineData("GET", NotesApi.Route, NotebookPermissions.ReadNotes)]
    [InlineData("GET", NotesApi.Route + "/{id:guid}", NotebookPermissions.ReadNotes)]
    [InlineData("POST", NotesApi.Route, NotebookPermissions.CreateNotes)]
    public void Route_OfEachUseCase_RequiresItsOwnPermission(string method, string route, string permission)
    {
        Assert.Equal(permission, RoutePermissions.Of(factory.Services, method, route));
    }

    [Theory]
    [InlineData("GET", "")]
    [InlineData("GET", "/{id}")]
    [InlineData("POST", "")]
    public async Task EveryRoute_AsEmployee_Returns403RequestForbidden(string method, string suffix)
    {
        using var client = factory.CreateClient().AsUser(TestUsers.Accountant);
        using var request = new HttpRequestMessage(new HttpMethod(method), NotesApi.Path(suffix.Replace("{id}", Guid.CreateVersion7().ToString(), StringComparison.Ordinal)));

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        await NotesApi.AssertProblemAsync(response, HttpStatusCode.Forbidden, "request.forbidden");
    }

    [Fact]
    public async Task Create_AsAdministrator_Returns201WithTheLocationOfTheTrimmedRecord()
    {
        using var client = Administrator();
        var name = NotesApi.UniqueName("Note");

        using var response = await NotesApi.PostAsync(client, new { name = $" {name}  " });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await NotesApi.ReadAsync<NoteResponse>(response);
        Assert.Equal(NotesApi.Path($"/{created.Id}"), response.Headers.Location);
        Assert.Equal(name, created.Name);
        Assert.Equal(7, created.Id.Version);
    }

    [Fact]
    public async Task Create_SameIdempotencyKeyTwice_AddsTheRecordOnceAndReplaysTheAnswer()
    {
        using var client = Administrator();
        var name = NotesApi.UniqueName("Note");
        var key = Guid.CreateVersion7().ToString();

        using var first = await NotesApi.PostAsync(client, new { name }, key);
        using var second = await NotesApi.PostAsync(client, new { name }, key);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.Equal("true", Assert.Single(second.Headers.GetValues(NotesApi.IdempotencyReplayedHeader)));
        var created = await NotesApi.ReadAsync<NoteResponse>(first);
        Assert.Equal(created, await NotesApi.ReadAsync<NoteResponse>(second));
        var page = await NotesApi.ListAsync(client, $"filter={NotesApi.Filter($"name:eq:{name}")}");
        Assert.Equal(created.Id, Assert.Single(page.Items).Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_BlankName_Returns400KeyedByName(string name)
    {
        using var client = Administrator();

        using var response = await NotesApi.PostAsync(client, new { name });

        var problem = await NotesApi.AssertInvalidRequestAsync(response);
        Assert.Equal("name", Assert.Single(problem.Errors.Keys));
    }

    [Fact]
    public async Task Create_NameLongerThanTheLimit_Returns400KeyedByName()
    {
        using var client = Administrator();

        using var response = await NotesApi.PostAsync(client, new { name = new string('a', NoteLimits.NameMaxLength + 1) });

        var problem = await NotesApi.AssertInvalidRequestAsync(response);
        Assert.Equal("name", Assert.Single(problem.Errors.Keys));
    }

    [Fact]
    public async Task Create_AsAdministrator_RecordsTheNameUnderTheModulesChangeKey()
    {
        using var client = Administrator();

        var created = await NotesApi.CreateAsync(client, NotesApi.UniqueName("Note"));

        var change = Assert.Single(await NotesApi.ChangesOfAsync(client, created.Id));
        Assert.Equal(ChangeOperation.Created, change.Operation);
        Assert.Equal(NotesApi.ChangeKey, change.EntityType);
        Assert.Equal(created.Id, change.EntityId);
        Assert.Equal(NotesApi.ChangeKey, change.SubjectType);
        Assert.Equal(created.Name, change.SubjectName);
        Assert.Equal(TestUsers.Administrator.ObjectId, change.ActorId);
        Assert.Equal(new RecordedValue("name", ChangeValueKind.Text, null, created.Name), Assert.Single(change.Changes));
    }

    [Fact]
    public async Task Get_CreatedRecord_ReturnsItAtItsLocation()
    {
        using var client = Administrator();
        using var created = await NotesApi.PostAsync(client, new { name = NotesApi.UniqueName("Note") });
        var added = await NotesApi.ReadAsync<NoteResponse>(created);

        using var response = await client.GetAsync(created.Headers.Location, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(added, await NotesApi.ReadAsync<NoteResponse>(response));
    }

    [Fact]
    public async Task Get_UnknownId_Returns404NotFound()
    {
        using var client = Administrator();

        using var response = await client.GetAsync(NotesApi.Path($"/{Guid.CreateVersion7()}"), TestContext.Current.CancellationToken);

        await NotesApi.AssertProblemAsync(response, HttpStatusCode.NotFound, "note.not-found");
    }

    [Fact]
    public async Task List_FilteredByName_ReturnsOnlyThatRecord()
    {
        using var client = Administrator();
        var created = await NotesApi.CreateAsync(client, NotesApi.UniqueName("Note"));
        await NotesApi.CreateAsync(client, NotesApi.UniqueName("Note"));

        var page = await NotesApi.ListAsync(client, $"filter={NotesApi.Filter($"name:eq:{created.Name}")}");

        Assert.Equal(created, Assert.Single(page.Items));
        Assert.Equal(1, page.TotalCount);
    }

    [Fact]
    public async Task List_WithoutASort_ReturnsTheRecordsByNameWhateverOrderTheyWereAddedIn()
    {
        using var client = Administrator();
        var probe = Guid.CreateVersion7().ToString("N");
        var second = await NotesApi.CreateAsync(client, $"B {probe}");
        var first = await NotesApi.CreateAsync(client, $"A {probe}");

        var page = await NotesApi.ListAsync(client, $"filter={NotesApi.Filter($"name:contains:{probe}")}");

        Assert.Equal([first.Id, second.Id], page.Items.Select(item => item.Id));
    }

    [Fact]
    public async Task List_SortedByNameDescending_ReturnsTheRecordsInThatOrder()
    {
        using var client = Administrator();
        var probe = Guid.CreateVersion7().ToString("N");
        var first = await NotesApi.CreateAsync(client, $"A {probe}");
        var second = await NotesApi.CreateAsync(client, $"B {probe}");

        var page = await NotesApi.ListAsync(client, $"sort=name:desc&filter={NotesApi.Filter($"name:contains:{probe}")}");

        Assert.Equal([second.Id, first.Id], page.Items.Select(item => item.Id));
    }

    [Theory]
    [InlineData("?sort=createdAt:asc")]
    [InlineData("?filter=createdAt%3Agt%3A2026-04-01")]
    public async Task List_FieldItDoesNotSortOrFilterBy_Returns400InvalidField(string query)
    {
        using var client = Administrator();

        using var response = await client.GetAsync(NotesApi.Path(query), TestContext.Current.CancellationToken);

        await NotesApi.AssertProblemAsync(response, HttpStatusCode.BadRequest, "query.invalid-field");
    }

    private HttpClient Administrator() => factory.CreateClient().AsUser(TestUsers.Administrator);
}

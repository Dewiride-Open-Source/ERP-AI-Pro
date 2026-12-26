using System.Net;
using Dewiride.Erp.BuildingBlocks.Attachments.Domain;
using Dewiride.Erp.Modules.Platform.Attachments.Contracts.Files;
using Dewiride.Erp.Modules.Platform.Attachments.Files.Endpoints.Responses;
using Dewiride.Erp.Modules.Platform.Attachments.IntegrationTests.Files.Endpoints;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;
using Dewiride.Erp.Testing.Authorization;

namespace Dewiride.Erp.Modules.Platform.Attachments.IntegrationTests.RecordFiles.Endpoints;

public sealed class RecordFileEndpointsTests(RecordFileEndpointsTests.Fixture fixture) : IClassFixture<RecordFileEndpointsTests.Fixture>
{
    private const string FilesOfARecord = "/api/platform/attachments/records/{recordType}/{recordId:guid}/files";

    [Theory]
    [InlineData("GET", FilesOfARecord)]
    [InlineData("POST", FilesOfARecord)]
    [InlineData("POST", $"{FilesOfARecord}/{{id:guid}}/download-links")]
    [InlineData("DELETE", $"{FilesOfARecord}/{{id:guid}}")]
    public void Route_OfEachUseCase_RequiresThePermissionToUseTheFilesOfRecords(string method, string route)
    {
        Assert.Equal(AttachmentsPermissions.UseRecordFiles, RoutePermissions.Of(fixture.Factory.Services, method, route));
    }

    [Fact]
    public async Task Post_FileOfARecordTheCallerMayChange_StoresItForThatRecordAlone()
    {
        using var client = fixture.Factory.CreateClient().AsUser(TestUsers.Administrator);
        var record = Guid.CreateVersion7();
        var fileName = $"{AttachmentsApi.UniqueToken()}-agreement.txt";

        var stored = await RecordFilesApi.UploadAsync(client, record, fileName);

        Assert.Equal(stored, Assert.Single(await RecordFilesApi.ListAsync(client, RecordFilesApi.Path(record))));
        Assert.Empty(await RecordFilesApi.ListAsync(client, RecordFilesApi.Path(Guid.CreateVersion7())));
        Assert.Empty(await RecordFilesApi.ListAsync(client, AttachmentsApi.Path($"?filter={Uri.EscapeDataString($"fileName:eq:{fileName}")}")));
    }

    [Fact]
    public async Task Get_SortedPage_FollowsTheListRequest()
    {
        using var client = fixture.Factory.CreateClient().AsUser(TestUsers.Administrator);
        var record = Guid.CreateVersion7();
        foreach (var name in new[] { "b.txt", "c.txt", "a.txt" })
        {
            await RecordFilesApi.UploadAsync(client, record, name);
        }

        Assert.Equal(["a.txt", "c.txt", "b.txt"], (await RecordFilesApi.ListAsync(client, RecordFilesApi.Path(record))).Select(file => file.FileName));
        Assert.Equal(["c.txt"], (await RecordFilesApi.ListAsync(client, RecordFilesApi.Path(record, "?sort=fileName&page=2&pageSize=2"))).Select(file => file.FileName));
        using var unknownField = await client.GetAsync(RecordFilesApi.Path(record, "?sort=recordId"), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, unknownField.StatusCode);
    }

    [Fact]
    public async Task ReaderOfTheRecord_SeesAndDownloadsItsFilesButAddsAndDeletesNone()
    {
        using var administrator = fixture.Factory.CreateClient().AsUser(TestUsers.Administrator);
        using var reader = fixture.Factory.CreateClient().AsUser(TestUsers.Accountant);
        var record = Guid.CreateVersion7();
        var stored = await RecordFilesApi.UploadAsync(administrator, record, "agreement.txt");

        Assert.Equal(stored, Assert.Single(await RecordFilesApi.ListAsync(reader, RecordFilesApi.Path(record))));
        using var linked = await reader.PostAsync(RecordFilesApi.Path(record, $"/{stored.Id}/download-links"), content: null, TestContext.Current.CancellationToken);
        var link = await linked.Content.ReadFromJsonAsync<DownloadLinkResponse>(AttachmentsApi.Json, TestContext.Current.CancellationToken);
        var text = await reader.GetStringAsync(new Uri(link!.Url, UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.StartsWith("agreement.txt ", text, StringComparison.Ordinal);

        using var added = await RecordFilesApi.PostFileAsync(reader, RecordFilesApi.Path(record), "refused", "refused.txt");
        await AttachmentsApi.AssertProblemAsync(added, HttpStatusCode.Forbidden, AttachmentErrors.RecordChangeForbidden.Code);
        using var deleted = await reader.DeleteAsync(RecordFilesApi.Path(record, $"/{stored.Id}"), TestContext.Current.CancellationToken);
        await AttachmentsApi.AssertProblemAsync(deleted, HttpStatusCode.Forbidden, AttachmentErrors.RecordChangeForbidden.Code);
        Assert.Equal(stored, Assert.Single(await RecordFilesApi.ListAsync(reader, RecordFilesApi.Path(record))));
    }

    [Fact]
    public async Task Delete_FileOfTheRecord_RemovesItAndStopsItsLinks()
    {
        using var client = fixture.Factory.CreateClient().AsUser(TestUsers.Administrator);
        var record = Guid.CreateVersion7();
        var stored = await RecordFilesApi.UploadAsync(client, record, "superseded.txt");
        using var linked = await client.PostAsync(RecordFilesApi.Path(record, $"/{stored.Id}/download-links"), content: null, TestContext.Current.CancellationToken);
        var link = await linked.Content.ReadFromJsonAsync<DownloadLinkResponse>(AttachmentsApi.Json, TestContext.Current.CancellationToken);

        using var deleted = await client.DeleteAsync(RecordFilesApi.Path(record, $"/{stored.Id}"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Empty(await RecordFilesApi.ListAsync(client, RecordFilesApi.Path(record)));
        using var opened = await client.GetAsync(new Uri(link!.Url, UriKind.Relative), TestContext.Current.CancellationToken);
        await AttachmentsApi.AssertProblemAsync(opened, HttpStatusCode.NotFound, AttachmentErrors.NotFound.Code);
        using var again = await client.DeleteAsync(RecordFilesApi.Path(record, $"/{stored.Id}"), TestContext.Current.CancellationToken);
        await AttachmentsApi.AssertProblemAsync(again, HttpStatusCode.NotFound, AttachmentErrors.NotFound.Code);
    }

    [Fact]
    public async Task FileOfARecord_AskedForWithoutItsRecord_IsNotFound()
    {
        using var client = fixture.Factory.CreateClient().AsUser(TestUsers.Administrator);
        var record = Guid.CreateVersion7();
        var stored = await RecordFilesApi.UploadAsync(client, record, "agreement.txt");

        foreach (var path in new[] { AttachmentsApi.Path($"/{stored.Id}"), RecordFilesApi.Path(Guid.CreateVersion7(), $"/{stored.Id}") })
        {
            using var deleted = await client.DeleteAsync(path, TestContext.Current.CancellationToken);
            await AttachmentsApi.AssertProblemAsync(deleted, HttpStatusCode.NotFound, AttachmentErrors.NotFound.Code);
            using var linked = await client.PostAsync(new Uri($"{path}/download-links", UriKind.Relative), content: null, TestContext.Current.CancellationToken);
            await AttachmentsApi.AssertProblemAsync(linked, HttpStatusCode.NotFound, AttachmentErrors.NotFound.Code);
        }

        using var read = await client.GetAsync(AttachmentsApi.Path($"/{stored.Id}"), TestContext.Current.CancellationToken);
        await AttachmentsApi.AssertProblemAsync(read, HttpStatusCode.NotFound, AttachmentErrors.NotFound.Code);
        Assert.Equal(stored, Assert.Single(await RecordFilesApi.ListAsync(client, RecordFilesApi.Path(record))));
    }

    [Theory]
    [InlineData(TestRecords.PapersKey)]
    [InlineData("platform.attachments.letters")]
    [InlineData("anything")]
    public async Task AnyRoute_RecordTheCallerMayNotSeeOrOfAnUnknownType_AnswersThatThereIsNoSuchRecord(string recordType)
    {
        using var client = fixture.Factory.CreateClient().AsUser(TestUsers.Administrator);

        await AssertNoSuchRecordAsync(client, recordType);
    }

    [Fact]
    public async Task AnyRoute_RecordOfAModuleSwitchedOff_AnswersThatThereIsNoSuchRecord()
    {
        await using var factory = new ErpApiFactory().WithTestServices(TestRecords.Register).WithFeature("Erp.Modules.Platform.Jobs", enabled: false);
        using var client = factory.CreateClient().AsUser(TestUsers.Administrator);

        await AssertNoSuchRecordAsync(client, TestRecords.RunsKey);
    }

    private static async Task AssertNoSuchRecordAsync(HttpClient client, string recordType)
    {
        var record = recordType == TestRecords.PapersKey ? TestRecords.Hidden : Guid.CreateVersion7();
        var file = $"/{Guid.CreateVersion7()}";

        using var listed = await client.GetAsync(RecordFilesApi.Path(record, recordType: recordType), TestContext.Current.CancellationToken);
        await AttachmentsApi.AssertProblemAsync(listed, HttpStatusCode.NotFound, AttachmentErrors.RecordNotFound.Code);
        using var added = await RecordFilesApi.PostFileAsync(client, RecordFilesApi.Path(record, recordType: recordType), "refused", "refused.txt");
        await AttachmentsApi.AssertProblemAsync(added, HttpStatusCode.NotFound, AttachmentErrors.RecordNotFound.Code);
        using var linked = await client.PostAsync(RecordFilesApi.Path(record, $"{file}/download-links", recordType), content: null, TestContext.Current.CancellationToken);
        await AttachmentsApi.AssertProblemAsync(linked, HttpStatusCode.NotFound, AttachmentErrors.RecordNotFound.Code);
        using var deleted = await client.DeleteAsync(RecordFilesApi.Path(record, file, recordType), TestContext.Current.CancellationToken);
        await AttachmentsApi.AssertProblemAsync(deleted, HttpStatusCode.NotFound, AttachmentErrors.RecordNotFound.Code);
    }

    public sealed class Fixture : IAsyncDisposable
    {
        public ErpApiFactory Factory { get; } = new ErpApiFactory().WithTestServices(TestRecords.Register);

        public ValueTask DisposeAsync() => Factory.DisposeAsync();
    }
}

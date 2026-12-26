using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Dewiride.Erp.BuildingBlocks.Endpoints.Paging;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Contacts.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Shared;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Engagements.Endpoints;

public sealed class EngagementFilesTests(ClientsHost host) : IClassFixture<ClientsHost>
{
    private const string Agreement = "Signed agreement.txt";

    private const string RecordNotFound = "attachment.record-not-found";

    [Fact]
    public async Task Files_AsFinance_AreAddedDownloadedAndRemovedAndRecordedUnderTheContract()
    {
        using var administrator = host.Administrator();
        var (_, engagement) = await AgreeAsync(administrator);
        using var finance = await host.SignInAsync("finance");

        var added = await AddAsync(finance, engagement);
        var text = await DownloadAsync(finance, engagement, added);
        using var removed = await finance.DeleteAsync(FilesOf(engagement, $"/{added.Id}"), TestContext.Current.CancellationToken);

        Assert.Equal($"Agreed for {engagement}", text);
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Empty(await ListAsync(finance, engagement));
        var history = (await ClientsApi.ChangesOfAsync(administrator, engagement)).Where(change => change.EntityType == "platform.attachments.files").ToList();
        Assert.Equal([ChangeOperation.Created, ChangeOperation.Deleted], history.Select(change => change.Operation));
        Assert.All(history, change => Assert.Equal((Agreement, EngagementsApi.ChangeKey, "Website rebuild"), (change.EntityName, change.SubjectType, change.SubjectName)));
    }

    [Fact]
    public async Task Files_AsAManager_AreReadButNeverAddedOrRemoved()
    {
        using var administrator = host.Administrator();
        var (_, engagement) = await AgreeAsync(administrator);
        var kept = await AddAsync(administrator, engagement);
        using var manager = await host.SignInAsync("manager");

        var text = await DownloadAsync(manager, engagement, kept);
        using var added = await PostAsync(manager, engagement);
        using var removed = await manager.DeleteAsync(FilesOf(engagement, $"/{kept.Id}"), TestContext.Current.CancellationToken);

        Assert.Equal($"Agreed for {engagement}", text);
        await ClientsApi.AssertProblemAsync(added, HttpStatusCode.Forbidden, "request.forbidden");
        await ClientsApi.AssertProblemAsync(removed, HttpStatusCode.Forbidden, "request.forbidden");
        Assert.Equal(kept, Assert.Single(await ListAsync(manager, engagement)));
    }

    [Theory]
    [InlineData]
    [InlineData("hr")]
    public async Task Files_AsAnEmployeeOrHr_AreAnsweredAsIfTheContractDidNotExist(params string[] roles)
    {
        using var administrator = host.Administrator();
        var (_, engagement) = await AgreeAsync(administrator);
        var kept = await AddAsync(administrator, engagement);
        using var person = await host.SignInAsync(roles);

        await AssertNoFilesAsync(person, engagement, kept);
    }

    [Fact]
    public async Task Files_OfADeletedContractAndOfOneOfADeletedClient_AreAnsweredAsIfTheContractDidNotExist()
    {
        using var administrator = host.Administrator();
        var (clientOfDeletedOne, deletedOne) = await AgreeAsync(administrator);
        var (deletedClient, oneOfDeletedClient) = await AgreeAsync(administrator);
        var first = await AddAsync(administrator, deletedOne);
        var second = await AddAsync(administrator, oneOfDeletedClient);

        using var noContract = await EngagementsApi.DeleteAsync(administrator, clientOfDeletedOne, deletedOne);
        using var noClient = await ClientsApi.DeleteAsync(administrator, deletedClient);

        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.NoContent), (noContract.StatusCode, noClient.StatusCode));
        await AssertNoFilesAsync(administrator, deletedOne, first);
        await AssertNoFilesAsync(administrator, oneOfDeletedClient, second);
    }

    private static async Task AssertNoFilesAsync(HttpClient person, Guid engagement, ContractFile file)
    {
        using var listed = await person.GetAsync(FilesOf(engagement), TestContext.Current.CancellationToken);
        using var linked = await person.PostAsync(FilesOf(engagement, $"/{file.Id}/download-links"), content: null, TestContext.Current.CancellationToken);
        using var added = await PostAsync(person, engagement);
        using var removed = await person.DeleteAsync(FilesOf(engagement, $"/{file.Id}"), TestContext.Current.CancellationToken);

        foreach (var response in new[] { listed, linked, added, removed })
        {
            await ClientsApi.AssertProblemAsync(response, HttpStatusCode.NotFound, RecordNotFound);
        }
    }

    private static async Task<(Guid ClientId, Guid Id)> AgreeAsync(HttpClient administrator)
    {
        var clientId = await ContactsApi.ClientAsync(administrator);
        var person = await CompanyApi.RegisterPersonAsync(administrator, "Anita Rao", CompanyApi.UniqueWorkEmail());

        return (clientId, (await EngagementsApi.CreateAsync(administrator, clientId, EngagementBody.FixedPrice(person.Id))).Id);
    }

    private static Uri FilesOf(Guid engagement, string suffix = "") => new($"/api/platform/attachments/records/{EngagementsApi.ChangeKey}/{engagement}/files{suffix}", UriKind.Relative);

    private static async Task<HttpResponseMessage> PostAsync(HttpClient person, Guid engagement)
    {
        using var file = new ByteArrayContent(Encoding.UTF8.GetBytes($"Agreed for {engagement}"));
        file.Headers.ContentType = MediaTypeHeaderValue.Parse("text/plain");
        using var content = new MultipartFormDataContent { { file, "file", Agreement } };

        return await person.PostAsync(FilesOf(engagement), content, TestContext.Current.CancellationToken);
    }

    private static async Task<ContractFile> AddAsync(HttpClient person, Guid engagement)
    {
        using var response = await PostAsync(person, engagement);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return await ClientsApi.ReadAsync<ContractFile>(response);
    }

    private static async Task<IReadOnlyList<ContractFile>> ListAsync(HttpClient person, Guid engagement)
    {
        using var response = await person.GetAsync(FilesOf(engagement), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return (await ClientsApi.ReadAsync<PagedResponse<ContractFile>>(response)).Items;
    }

    private static async Task<string> DownloadAsync(HttpClient person, Guid engagement, ContractFile file)
    {
        using var response = await person.PostAsync(FilesOf(engagement, $"/{file.Id}/download-links"), content: null, TestContext.Current.CancellationToken);
        Assert.True(response.IsSuccessStatusCode);
        var link = await ClientsApi.ReadAsync<ContractFileLink>(response);

        return await person.GetStringAsync(new Uri(link.Url, UriKind.Relative), TestContext.Current.CancellationToken);
    }

    private sealed record ContractFile(Guid Id, string FileName);

    private sealed record ContractFileLink(string Url);
}

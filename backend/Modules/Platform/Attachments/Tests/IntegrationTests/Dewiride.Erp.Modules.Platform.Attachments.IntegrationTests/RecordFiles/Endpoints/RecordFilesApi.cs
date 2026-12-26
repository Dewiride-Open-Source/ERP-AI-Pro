using System.Net;
using Dewiride.Erp.BuildingBlocks.Endpoints.Paging;
using Dewiride.Erp.Modules.Platform.Attachments.Files.Endpoints.Responses;
using Dewiride.Erp.Modules.Platform.Attachments.IntegrationTests.Files.Endpoints;

namespace Dewiride.Erp.Modules.Platform.Attachments.IntegrationTests.RecordFiles.Endpoints;

internal static class RecordFilesApi
{
    public static Uri Path(Guid recordId, string suffix = "", string recordType = TestRecords.PapersKey) => AttachmentsApi.Path($"/records/{recordType}/{recordId}/files{suffix}");

    public static async Task<HttpResponseMessage> PostFileAsync(HttpClient client, Uri path, string text, string fileName)
    {
        using var content = AttachmentsApi.FileContent(SampleFiles.Text(text), SampleFiles.TextType, fileName);

        return await client.PostAsync(path, content, TestContext.Current.CancellationToken);
    }

    public static async Task<AttachmentResponse> UploadAsync(HttpClient client, Guid recordId, string fileName)
    {
        using var response = await PostFileAsync(client, Path(recordId), $"{fileName} {AttachmentsApi.UniqueToken()}", fileName);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var file = await response.Content.ReadFromJsonAsync<AttachmentResponse>(AttachmentsApi.Json, TestContext.Current.CancellationToken);
        Assert.NotNull(file);

        return file;
    }

    public static async Task<IReadOnlyList<AttachmentResponse>> ListAsync(HttpClient client, Uri path)
    {
        var page = await client.GetFromJsonAsync<PagedResponse<AttachmentResponse>>(path, AttachmentsApi.Json, TestContext.Current.CancellationToken);
        Assert.NotNull(page);

        return page.Items;
    }
}

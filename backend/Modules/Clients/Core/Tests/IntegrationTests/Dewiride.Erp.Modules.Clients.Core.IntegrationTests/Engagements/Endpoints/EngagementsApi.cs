using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Dewiride.Erp.BuildingBlocks.Endpoints.Paging;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Endpoints.Responses;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Engagements.Endpoints;

internal static class EngagementsApi
{
    public const string ChangeKey = "clients.core.engagements";

    public const string RateChangeKey = "clients.core.engagement-rates";

    public const string MilestoneChangeKey = "clients.core.engagement-milestones";

    public static Uri Path(Guid clientId, string suffix = "") => ClientsApi.Path($"/{clientId}/engagements{suffix}");

    public static JsonObject JsonOf(EngagementBody body) => JsonSerializer.SerializeToNode(body, ClientsApi.Json)!.AsObject();

    public static async Task<HttpResponseMessage> PostAsync<TBody>(HttpClient client, Guid clientId, TBody body, string? idempotencyKey = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Path(clientId)) { Content = JsonContent.Create(body, options: ClientsApi.Json) };
        request.Headers.Add(ClientsApi.IdempotencyKeyHeader, idempotencyKey ?? Guid.CreateVersion7().ToString());

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public static async Task<EngagementResponse> CreateAsync(HttpClient client, Guid clientId, EngagementBody body)
    {
        using var response = await PostAsync(client, clientId, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return await ClientsApi.ReadAsync<EngagementResponse>(response);
    }

    public static async Task<HttpResponseMessage> PutAsync(HttpClient client, Guid clientId, Guid id, EngagementBody body, string version)
    {
        var change = JsonOf(body);
        change["version"] = version;

        return await client.PutAsJsonAsync(Path(clientId, $"/{id}"), change, ClientsApi.Json, TestContext.Current.CancellationToken);
    }

    public static async Task<EngagementResponse> ChangeAsync(HttpClient client, Guid clientId, EngagementResponse engagement, EngagementBody body)
    {
        using var response = await PutAsync(client, clientId, engagement.Id, body, engagement.Version);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await ClientsApi.ReadAsync<EngagementResponse>(response);
    }

    public static async Task<HttpResponseMessage> DeleteAsync(HttpClient client, Guid clientId, Guid id) =>
        await client.DeleteAsync(Path(clientId, $"/{id}"), TestContext.Current.CancellationToken);

    public static async Task<HttpResponseMessage> GetAsync(HttpClient client, Guid clientId, Guid id) =>
        await client.GetAsync(Path(clientId, $"/{id}"), TestContext.Current.CancellationToken);

    public static async Task<EngagementResponse> ReadAsync(HttpClient client, Guid clientId, Guid id)
    {
        using var response = await GetAsync(client, clientId, id);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await ClientsApi.ReadAsync<EngagementResponse>(response);
    }

    public static async Task<PagedResponse<EngagementSummaryResponse>> ListAsync(HttpClient client, Guid clientId, string query = "")
    {
        using var response = await client.GetAsync(Path(clientId, query), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await ClientsApi.ReadAsync<PagedResponse<EngagementSummaryResponse>>(response);
    }

    // The response's lists compare by reference, so what a contract holds is compared as the JSON the API answered.
    public static void AssertSame(EngagementResponse expected, EngagementResponse actual) =>
        Assert.Equal(JsonSerializer.Serialize(expected, ClientsApi.Json), JsonSerializer.Serialize(actual, ClientsApi.Json));
}

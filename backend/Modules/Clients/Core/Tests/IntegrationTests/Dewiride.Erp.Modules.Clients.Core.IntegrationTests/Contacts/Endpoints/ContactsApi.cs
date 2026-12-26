using System.Net;
using System.Text.Json;
using Dewiride.Erp.BuildingBlocks.Endpoints.Paging;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Endpoints.Responses;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Contacts.Endpoints;

internal static class ContactsApi
{
    public const string ChangeKey = "clients.core.contacts";

    public static Uri Path(Guid clientId, string suffix = "") => ClientsApi.Path($"/{clientId}/contacts{suffix}");

    public static async Task<Guid> ClientAsync(HttpClient client) => (await ClientsApi.CreateAsync(client, ClientBody.Unregistered())).Id;

    public static async Task<HttpResponseMessage> PostAsync<TBody>(HttpClient client, Guid clientId, TBody body, string? idempotencyKey = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Path(clientId)) { Content = JsonContent.Create(body, options: ClientsApi.Json) };
        request.Headers.Add(ClientsApi.IdempotencyKeyHeader, idempotencyKey ?? Guid.CreateVersion7().ToString());

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public static async Task<ContactResponse> CreateAsync(HttpClient client, Guid clientId, ContactBody body)
    {
        using var response = await PostAsync(client, clientId, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return await ClientsApi.ReadAsync<ContactResponse>(response);
    }

    public static async Task<HttpResponseMessage> ChangeAsync(HttpClient client, Guid clientId, Guid id, ContactBody body, string version)
    {
        var change = JsonSerializer.SerializeToNode(body, ClientsApi.Json)!.AsObject();
        change["version"] = version;

        return await client.PutAsJsonAsync(Path(clientId, $"/{id}"), change, ClientsApi.Json, TestContext.Current.CancellationToken);
    }

    public static async Task<HttpResponseMessage> DeleteAsync(HttpClient client, Guid clientId, Guid id) =>
        await client.DeleteAsync(Path(clientId, $"/{id}"), TestContext.Current.CancellationToken);

    public static async Task<HttpResponseMessage> GetAsync(HttpClient client, Guid clientId, Guid id) =>
        await client.GetAsync(Path(clientId, $"/{id}"), TestContext.Current.CancellationToken);

    public static async Task<PagedResponse<ContactResponse>> ListAsync(HttpClient client, Guid clientId, string query = "")
    {
        using var response = await client.GetAsync(Path(clientId, query), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await ClientsApi.ReadAsync<PagedResponse<ContactResponse>>(response);
    }

    // The response's list compares by reference, so what a contact holds is compared as the JSON the API answered.
    public static void AssertSame(ContactResponse expected, ContactResponse actual) =>
        Assert.Equal(JsonSerializer.Serialize(expected, ClientsApi.Json), JsonSerializer.Serialize(actual, ClientsApi.Json));
}

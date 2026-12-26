using System.Net;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Shared;

// The people and designations of the company belong to another module, so a test makes them through its routes, as an
// administrator does.
internal static class CompanyApi
{
    private const string PeopleRoute = "/api/identity/users";

    public static string UniqueWorkEmail() => $"person.{Guid.CreateVersion7():N}@dewiride.test";

    public static async Task<RegisteredPerson> RegisterPersonAsync(HttpClient administrator, string displayName, string workEmail, params string[] roles) =>
        await PostAsync<RegisteredPerson>(administrator, PeopleRoute, new { displayName, workEmail, roles });

    public static async Task DeactivateAsync(HttpClient administrator, RegisteredPerson person)
    {
        using var response = await administrator.PutAsJsonAsync(
            new Uri($"{PeopleRoute}/{person.Id}/status", UriKind.Relative),
            new { status = "deactivated", version = person.Version },
            ClientsApi.Json,
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    public static async Task<AddedDesignation> AddDesignationAsync(HttpClient administrator, string title) =>
        await PostAsync<AddedDesignation>(administrator, $"{PeopleRoute}/designations", new { name = ClientBody.UniqueName(title) });

    public static async Task DeleteDesignationAsync(HttpClient administrator, AddedDesignation designation)
    {
        using var response = await administrator.DeleteAsync(new Uri($"{PeopleRoute}/designations/{designation.Id}", UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private static async Task<T> PostAsync<T>(HttpClient administrator, string route, object body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(route, UriKind.Relative)) { Content = JsonContent.Create(body, options: ClientsApi.Json) };
        request.Headers.Add(ClientsApi.IdempotencyKeyHeader, Guid.CreateVersion7().ToString());
        using var response = await administrator.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return await ClientsApi.ReadAsync<T>(response);
    }
}

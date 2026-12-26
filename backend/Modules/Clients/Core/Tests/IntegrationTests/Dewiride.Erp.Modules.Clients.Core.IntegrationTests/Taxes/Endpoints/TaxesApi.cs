using System.Net;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.Taxes.Endpoints.Responses;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Taxes.Endpoints;

internal static class TaxesApi
{
    public const string DeductionsRoute = "/api/clients/core/tax-deductions";

    public static async Task<HttpResponseMessage> GetAsync(HttpClient client, Guid clientId, string? on = null) =>
        await client.GetAsync(ClientsApi.Path($"/{clientId}/taxes{QueryOf(on)}"), TestContext.Current.CancellationToken);

    public static async Task<ClientTaxesResponse> ReadAsync(HttpClient client, Guid clientId, string? on = null)
    {
        using var response = await GetAsync(client, clientId, on);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await ClientsApi.ReadAsync<ClientTaxesResponse>(response);
    }

    public static async Task<HttpResponseMessage> GetDeductionsAsync(HttpClient client, string? on = null) =>
        await client.GetAsync(new Uri(DeductionsRoute + QueryOf(on), UriKind.Relative), TestContext.Current.CancellationToken);

    public static async Task<TaxDeductionsResponse> ReadDeductionsAsync(HttpClient client, string? on = null)
    {
        using var response = await GetDeductionsAsync(client, on);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await ClientsApi.ReadAsync<TaxDeductionsResponse>(response);
    }

    private static string QueryOf(string? on) => on is null ? "" : $"?on={on}";
}

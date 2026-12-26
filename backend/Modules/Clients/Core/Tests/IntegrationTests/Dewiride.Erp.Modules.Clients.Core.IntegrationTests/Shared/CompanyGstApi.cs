using System.Net;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Shared;

// The company's GST number and its letters of undertaking belong to another module, so a test enters them through its routes, as
// Finance does.
internal static class CompanyGstApi
{
    private const string Route = "/api/finance/core/gst-registration";

    public static Task EnterNumberAsync(HttpClient finance, string gstin) => PostAsync(finance, Route, new { gstin });

    public static Task EnterLetterAsync(HttpClient finance, string financialYear, string number) =>
        PostAsync(finance, $"{Route}/letters-of-undertaking", new { financialYear, number });

    private static async Task PostAsync(HttpClient finance, string route, object body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(route, UriKind.Relative)) { Content = JsonContent.Create(body, options: ClientsApi.Json) };
        request.Headers.Add(ClientsApi.IdempotencyKeyHeader, Guid.CreateVersion7().ToString());
        using var response = await finance.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}

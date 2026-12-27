using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Dewiride.Erp.BuildingBlocks.Endpoints.Paging;
using Dewiride.Erp.BuildingBlocks.Endpoints.Results;
using Dewiride.Erp.Modules.Clients.Core.Clients.Endpoints.Responses;
using Microsoft.AspNetCore.Mvc;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;

// Every host of the test process keeps its records and their change records in the one test database, so a test reads only
// the records it made itself: by their ids, or by names it made unique.
internal static class ClientsApi
{
    public const string Route = "/api/clients/core/clients";

    public const string ChangeKey = "clients.core.clients";

    public const string IdempotencyKeyHeader = "Idempotency-Key";

    public const string IdempotencyReplayedHeader = "Idempotency-Replayed";

    private const string ChangesRoute = "/api/platform/audit/changes";

    public static JsonSerializerOptions Json { get; } = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    public static Uri Path(string suffix = "") => new(Route + suffix, UriKind.Relative);

    public static string Filter(string filter) => Uri.EscapeDataString(filter);

    public static JsonObject JsonOf(ClientBody body) => JsonSerializer.SerializeToNode(body, Json)!.AsObject();

    public static async Task<HttpResponseMessage> PostAsync<TBody>(HttpClient client, TBody body, string? idempotencyKey = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Path()) { Content = JsonContent.Create(body, options: Json) };
        request.Headers.Add(IdempotencyKeyHeader, idempotencyKey ?? Guid.CreateVersion7().ToString());

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public static Task<HttpResponseMessage> ImportAsync(HttpClient client, params ClientBody?[] rows) =>
        ImportAsync(client, rows, Guid.CreateVersion7().ToString());

    public static async Task<HttpResponseMessage> ImportAsync(HttpClient client, ClientBody?[] rows, string idempotencyKey)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Path("/imports")) { Content = JsonContent.Create(new { clients = rows }, options: Json) };
        request.Headers.Add(IdempotencyKeyHeader, idempotencyKey);

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public static async Task<HttpResponseMessage> CheckImportAsync(HttpClient client, params ClientBody?[] rows) =>
        await client.PostAsJsonAsync(Path("/imports/check"), new { clients = rows }, Json, TestContext.Current.CancellationToken);

    public static async Task<ClientResponse> CreateAsync(HttpClient client, ClientBody body)
    {
        using var response = await PostAsync(client, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return await ReadAsync<ClientResponse>(response);
    }

    public static async Task<HttpResponseMessage> ChangeAsync(HttpClient client, Guid id, ClientBody body, string version)
    {
        var change = JsonOf(body);
        change["version"] = version;

        return await client.PutAsJsonAsync(Path($"/{id}"), change, Json, TestContext.Current.CancellationToken);
    }

    public static async Task<HttpResponseMessage> ChangeStatusAsync(HttpClient client, Guid id, string status, string version) =>
        await client.PutAsJsonAsync(Path($"/{id}/status"), new { status, version }, Json, TestContext.Current.CancellationToken);

    public static async Task<HttpResponseMessage> ChangeTaxDeductionAsync(HttpClient client, Guid id, string? taxDeduction, string version) =>
        await client.PutAsJsonAsync(Path($"/{id}/tax-deduction"), new { taxDeduction, version }, Json, TestContext.Current.CancellationToken);

    public static async Task<HttpResponseMessage> DeleteAsync(HttpClient client, Guid id) =>
        await client.DeleteAsync(Path($"/{id}"), TestContext.Current.CancellationToken);

    public static async Task<HttpResponseMessage> GetAsync(HttpClient client, Guid id) =>
        await client.GetAsync(Path($"/{id}"), TestContext.Current.CancellationToken);

    public static async Task<PagedResponse<ClientResponse>> ListAsync(HttpClient client, string query)
    {
        using var response = await client.GetAsync(Path($"?{query}"), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await ReadAsync<PagedResponse<ClientResponse>>(response);
    }

    public static async Task<IReadOnlyList<RecordedChange>> ChangesOfAsync(HttpClient administrator, Guid subjectId)
    {
        var filter = Filter($"subjectId:eq:{subjectId}");
        using var response = await administrator.GetAsync(new Uri($"{ChangesRoute}?sort=occurredAt:asc&pageSize=200&filter={filter}", UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return (await ReadAsync<PagedResponse<RecordedChange>>(response)).Items;
    }

    public static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        var value = await response.Content.ReadFromJsonAsync<T>(Json, TestContext.Current.CancellationToken);
        Assert.NotNull(value);

        return value;
    }

    public static Task<ProblemDetails> AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code) =>
        ReadProblemAsync<ProblemDetails>(response, status, code);

    public static async Task AssertInvalidAsync(HttpResponseMessage response, string code, string member)
    {
        var problem = await AssertRefusedAsync(response, code);

        Assert.Equal(member, Assert.Single(problem.Errors.Keys));
    }

    public static Task<HttpValidationProblemDetails> AssertRefusedAsync(HttpResponseMessage response, string code) =>
        ReadProblemAsync<HttpValidationProblemDetails>(response, HttpStatusCode.BadRequest, code);

    private static async Task<TProblem> ReadProblemAsync<TProblem>(HttpResponseMessage response, HttpStatusCode status, string code)
        where TProblem : ProblemDetails
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<TProblem>(TestContext.Current.CancellationToken);
        Assert.NotNull(problem);
        Assert.Equal((int)status, problem.Status);
        Assert.Equal($"/problems/{code}", problem.Type);
        Assert.Equal(code, problem.Extensions[ResultExtensions.CodeExtension]?.ToString());

        return problem;
    }
}

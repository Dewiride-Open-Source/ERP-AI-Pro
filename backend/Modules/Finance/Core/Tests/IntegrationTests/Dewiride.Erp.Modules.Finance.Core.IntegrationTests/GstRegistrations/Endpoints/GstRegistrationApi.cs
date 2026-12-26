using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dewiride.Erp.BuildingBlocks.Endpoints.Paging;
using Dewiride.Erp.BuildingBlocks.Endpoints.Results;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Endpoints.Responses;
using Dewiride.Erp.Modules.Finance.Core.IntegrationTests.Shared;
using Microsoft.AspNetCore.Mvc;

namespace Dewiride.Erp.Modules.Finance.Core.IntegrationTests.GstRegistrations.Endpoints;

internal static class GstRegistrationApi
{
    public const string Route = "/api/finance/core/gst-registration";

    public const string LetterRoute = "/letters-of-undertaking";

    public const string IdempotencyKeyHeader = "Idempotency-Key";

    private const string IdempotencyReplayedHeader = "Idempotency-Replayed";

    private const string ChangesRoute = "/api/platform/audit/changes";

    public static JsonSerializerOptions Json { get; } = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    public static Uri Path(string suffix = "") => new(Route + suffix, UriKind.Relative);

    public static async Task<GstRegistrationResponse> ReadAsync(HttpClient client)
    {
        using var response = await client.GetAsync(Path(), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await ReadAsync<GstRegistrationResponse>(response);
    }

    public static Task<HttpResponseMessage> EnterAsync(HttpClient client, string? gstin, string? idempotencyKey = null) =>
        PostAsync(client, Path(), new { gstin }, idempotencyKey);

    public static async Task<GstRegistrationResponse> EnteredAsync(HttpClient client, string gstin)
    {
        using var response = await EnterAsync(client, gstin);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return await ReadAsync<GstRegistrationResponse>(response);
    }

    public static Task<HttpResponseMessage> ChangeAsync(HttpClient client, string? gstin, string? version) =>
        client.PutAsJsonAsync(Path(), new { gstin, version }, Json, TestContext.Current.CancellationToken);

    public static async Task<GstRegistrationResponse> ChangedAsync(HttpClient client, string gstin, string? version)
    {
        using var response = await ChangeAsync(client, gstin, version);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await ReadAsync<GstRegistrationResponse>(response);
    }

    public static Task<HttpResponseMessage> EnterLetterAsync(HttpClient client, string? financialYear, string? number, string? idempotencyKey = null) =>
        PostAsync(client, Path(LetterRoute), new { financialYear, number }, idempotencyKey);

    public static async Task<GstRegistrationResponse> EnteredLetterAsync(HttpClient client, string financialYear, string number)
    {
        using var response = await EnterLetterAsync(client, financialYear, number);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return await ReadAsync<GstRegistrationResponse>(response);
    }

    public static Task<HttpResponseMessage> ChangeLetterAsync(HttpClient client, string financialYear, string? number, string? version) =>
        client.PutAsJsonAsync(Path($"{LetterRoute}/{financialYear}"), new { number, version }, Json, TestContext.Current.CancellationToken);

    public static async Task<GstRegistrationResponse> ChangedLetterAsync(HttpClient client, string financialYear, string number, string? version)
    {
        using var response = await ChangeLetterAsync(client, financialYear, number, version);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await ReadAsync<GstRegistrationResponse>(response);
    }

    public static Task<HttpResponseMessage> DeleteLetterAsync(HttpClient client, string financialYear) =>
        client.DeleteAsync(Path($"{LetterRoute}/{financialYear}"), TestContext.Current.CancellationToken);

    // The registration keeps its id through every test of the process, so a test reads the changes of the person it signed in.
    public static async Task<IReadOnlyList<RecordedChange>> ChangesByAsync(HttpClient administrator, Guid actorId)
    {
        var filter = Uri.EscapeDataString($"actorId:eq:{actorId}");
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

    public static async Task AssertReplayedAsync(HttpResponseMessage first, HttpResponseMessage second)
    {
        Assert.Equal((HttpStatusCode.Created, HttpStatusCode.Created), (first.StatusCode, second.StatusCode));
        Assert.Equal("true", Assert.Single(second.Headers.GetValues(IdempotencyReplayedHeader)));
        Assert.Equal(first.Headers.Location, second.Headers.Location);
        Assert.Equivalent(await ReadAsync<GstRegistrationResponse>(first), await ReadAsync<GstRegistrationResponse>(second), strict: true);
    }

    public static Task<ProblemDetails> AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code) =>
        ReadProblemAsync<ProblemDetails>(response, status, code);

    public static async Task AssertInvalidAsync(HttpResponseMessage response, string code, string member)
    {
        var problem = await ReadProblemAsync<HttpValidationProblemDetails>(response, HttpStatusCode.BadRequest, code);

        Assert.Equal(member, Assert.Single(problem.Errors.Keys));
    }

    private static async Task<HttpResponseMessage> PostAsync(HttpClient client, Uri path, object body, string? idempotencyKey)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body, options: Json) };
        request.Headers.Add(IdempotencyKeyHeader, idempotencyKey ?? Guid.CreateVersion7().ToString());

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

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

using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Endpoints.Paging;
using Dewiride.Erp.BuildingBlocks.Endpoints.Results;
using Dewiride.Erp.Modules.Platform.Email.Messages.Endpoints.Responses;
using Microsoft.AspNetCore.Mvc;

namespace Dewiride.Erp.Modules.Platform.Email.IntegrationTests.Messages.Endpoints;

// The log holds the emails of every test of the process, so a test lists the emails of recipients whose addresses are its own.
internal static class EmailApi
{
    public const string Route = "/api/platform/email";

    public const string IdempotencyKeyHeader = "Idempotency-Key";

    public static JsonSerializerOptions Json { get; } = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    public static Uri DeliveryPath { get; } = new($"{Route}/delivery", UriKind.Relative);

    public static Uri TestsPath { get; } = new($"{Route}/messages/tests", UriKind.Relative);

    public static Uri MessagesPath(string query = "") => new($"{Route}/messages{query}", UriKind.Relative);

    public static Uri SendAgainPath(Guid id) => new($"{Route}/messages/{id}/send-again", UriKind.Relative);

    public static Uri RouteFor(string template) => new(Route + template.Replace("{id}", Guid.CreateVersion7().ToString(), StringComparison.Ordinal), UriKind.Relative);

    public static async Task<PagedResponse<EmailResponse>> ListAsync(HttpClient client, EmailRecipient recipient, string moreTerms = "", string moreQuery = "")
    {
        ArgumentNullException.ThrowIfNull(recipient);

        var terms = Uri.EscapeDataString($"text:contains:{recipient.Address}{moreTerms}");
        using var response = await client.GetAsync(MessagesPath($"?filter={terms}{moreQuery}"), TestContext.Current.CancellationToken);

        return await ReadAsync<PagedResponse<EmailResponse>>(response, HttpStatusCode.OK);
    }

    public static async Task<HttpResponseMessage> SendTestAsync(HttpClient client, string idempotencyKey)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, TestsPath);
        request.Headers.Add(IdempotencyKeyHeader, idempotencyKey);

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public static Task<HttpResponseMessage> SendAgainAsync(HttpClient client, Guid id) =>
        client.PostAsync(SendAgainPath(id), content: null, TestContext.Current.CancellationToken);

    public static async Task<T> ReadAsync<T>(HttpResponseMessage response, HttpStatusCode status)
    {
        Assert.Equal(status, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<T>(Json, TestContext.Current.CancellationToken);
        Assert.NotNull(body);

        return body;
    }

    public static async Task<ProblemDetails> AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(TestContext.Current.CancellationToken);
        Assert.NotNull(problem);
        Assert.Equal((int)status, problem.Status);
        Assert.Equal($"/problems/{code}", problem.Type);
        Assert.Equal(code, problem.Extensions[ResultExtensions.CodeExtension]?.ToString());

        return problem;
    }
}

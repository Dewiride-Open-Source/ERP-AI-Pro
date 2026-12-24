using System.Net;
using System.Text.Json;
using Polly;

namespace Dewiride.Erp.BuildingBlocks.Authentication.Graph;

internal static class GraphFaults
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // The resilience handler rejects a request once it gives up, and the HTTP client's own time limit surfaces as a cancellation
    // nobody asked for.
    public static bool IsUnreachable(Exception exception, CancellationToken cancellationToken) =>
        exception is HttpRequestException or ExecutionRejectedException
        || (exception is TaskCanceledException && !cancellationToken.IsCancellationRequested);

    public static bool IsUnavailable(HttpStatusCode status) =>
        status is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests or >= HttpStatusCode.InternalServerError;

    // Null for an answer whose body is not Graph's, such as the page of a proxy in between.
    public static async Task<string?> CodeOfAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(response);

        try
        {
            var body = await response.Content.ReadFromJsonAsync<GraphErrorBody>(Json, cancellationToken).ConfigureAwait(false);

            return body?.Error?.Code;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed record GraphErrorBody(GraphError? Error);

    private sealed record GraphError(string? Code);
}

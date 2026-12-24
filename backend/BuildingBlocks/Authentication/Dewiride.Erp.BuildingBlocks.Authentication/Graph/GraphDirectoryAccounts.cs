using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dewiride.Erp.BuildingBlocks.Application.Actors.PeopleDirectory;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Microsoft.Extensions.Logging;
using Microsoft.Identity.Abstractions;

namespace Dewiride.Erp.BuildingBlocks.Authentication.Graph;

// The token is the application's own, acquired with the registration and certificate of the sign-in scheme, because whether
// an account is enabled is beyond the basic profile a person's directory token reads: it carries the application permission
// User.Read.All. Graph takes at most 15 values in an in filter (Microsoft Graph, "Known issues", query parameters), so the ids
// are asked 15 at a time, and an id its request's answer leaves out belongs to an account the directory does not hold. A next
// page is followed only on Graph itself, the one host the token is for; an answer of more pages than a request can ask ids, or
// one naming an account it was not asked about or not saying whether it is enabled, is no answer Graph gives. Entra refusing
// the token (400, 401 or 403 from its token endpoint) or Graph refusing it (401 or 403) is a refusal; Entra or Graph
// unreachable, or still failing or throttling once the resilience handler gives up, is unavailable; any other answer is a fault
// of the ERP and fails the request. The ids travel in the query string, which the HTTP client's logs and traces redact, and the
// logs here name the operation, the status and the error codes only.
internal sealed partial class GraphDirectoryAccounts(
    HttpClient client,
    IAuthorizationHeaderProvider authorizationHeaders,
    ILogger<GraphDirectoryAccounts> logger) : IDirectoryAccounts
{
    public const int MaxIdsPerRequest = 15;

    private const string Operation = "directory account check";

    private const string SelectedProperties = "id,accountEnabled";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<Result<IReadOnlyDictionary<Guid, DirectoryAccountState>>> StatesOfAsync(IReadOnlyCollection<Guid> objectIds, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(objectIds);

        var states = new Dictionary<Guid, DirectoryAccountState>();
        var asked = objectIds.Distinct().ToArray();
        if (asked.Length == 0)
        {
            return states;
        }

        var authorization = await GraphApplicationToken
            .AcquireAsync(authorizationHeaders, logger, Operation, DirectoryErrors.AccountsAccessDenied, DirectoryErrors.Unavailable, cancellationToken)
            .ConfigureAwait(false);
        if (authorization.IsFailure)
        {
            return authorization.Error!;
        }

        foreach (var chunk in asked.Chunk(MaxIdsPerRequest))
        {
            var enabled = await EnabledAccountsAsync(chunk, authorization.Value, cancellationToken).ConfigureAwait(false);
            if (enabled.IsFailure)
            {
                return enabled.Error!;
            }

            foreach (var objectId in chunk)
            {
                states[objectId] = StateOf(enabled.Value, objectId);
            }
        }

        return states;
    }

    internal static string FilterPath(IEnumerable<Guid> objectIds)
    {
        var filter = $"id in ({string.Join(',', objectIds.Select(objectId => $"'{objectId:D}'"))})";

        return $"users?$filter={Uri.EscapeDataString(filter)}&$select={SelectedProperties}";
    }

    internal static Uri NextPage(string nextLink) =>
        Uri.TryCreate(nextLink, UriKind.Absolute, out var next)
        && string.Equals(next.GetLeftPart(UriPartial.Authority), MicrosoftGraph.BaseAddress.GetLeftPart(UriPartial.Authority), StringComparison.Ordinal)
            ? next
            : throw new InvalidOperationException($"Microsoft Graph answered the {Operation} with a next page outside {MicrosoftGraph.BaseAddress.GetLeftPart(UriPartial.Authority)}, where the application's token is never sent.");

    private static DirectoryAccountState StateOf(Dictionary<Guid, bool> enabled, Guid objectId)
    {
        if (!enabled.TryGetValue(objectId, out var isEnabled))
        {
            return DirectoryAccountState.Deleted;
        }

        return isEnabled ? DirectoryAccountState.Enabled : DirectoryAccountState.Disabled;
    }

    private async Task<Result<Dictionary<Guid, bool>>> EnabledAccountsAsync(Guid[] chunk, AuthenticationHeaderValue authorization, CancellationToken cancellationToken)
    {
        var enabled = new Dictionary<Guid, bool>();
        var address = new Uri(FilterPath(chunk), UriKind.Relative);
        for (var page = 1; page <= MaxIdsPerRequest; page++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, address);
            request.Headers.Authorization = authorization;
            var sent = await SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (sent.IsFailure)
            {
                return sent.Error!;
            }

            using var response = sent.Value;
            if (!response.IsSuccessStatusCode)
            {
                return await RefusalAsync(response, cancellationToken).ConfigureAwait(false);
            }

            var accounts = await response.Content.ReadFromJsonAsync<AccountsPage>(Json, cancellationToken).ConfigureAwait(false)
                ?? throw new InvalidOperationException($"Microsoft Graph answered the {Operation} without a body.");
            foreach (var account in accounts.Value ?? [])
            {
                if (!Guid.TryParse(account.Id, out var objectId) || !chunk.Contains(objectId) || account.AccountEnabled is not { } isEnabled)
                {
                    throw new InvalidOperationException($"Microsoft Graph answered the {Operation} with an account it was not asked about or without whether the account is enabled.");
                }

                enabled[objectId] = isEnabled;
            }

            if (accounts.NextLink is null)
            {
                return enabled;
            }

            address = NextPage(accounts.NextLink);
        }

        throw new InvalidOperationException($"Microsoft Graph answered the {Operation} of {chunk.Length} accounts with more than {MaxIdsPerRequest} pages.");
    }

    private async Task<Result<HttpResponseMessage>> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            return await client.SendAsync(request, HttpCompletionOption.ResponseContentRead, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (GraphFaults.IsUnreachable(exception, cancellationToken))
        {
            LogUnreachable(logger, exception, Operation);
            return DirectoryErrors.Unavailable;
        }
    }

    private async Task<Error> RefusalAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var status = (int)response.StatusCode;
        var code = await GraphFaults.CodeOfAsync(response, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            LogRefused(logger, Operation, status, code);
            return DirectoryErrors.AccountsAccessDenied;
        }

        if (GraphFaults.IsUnavailable(response.StatusCode))
        {
            LogUnavailable(logger, Operation, status, code);
            return DirectoryErrors.Unavailable;
        }

        throw new InvalidOperationException($"Microsoft Graph answered the {Operation} with {status} {code}.");
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Microsoft Graph refused the {Operation} with {StatusCode} {GraphErrorCode}")]
    private static partial void LogRefused(ILogger logger, string operation, int statusCode, string? graphErrorCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Microsoft Graph could not answer the {Operation}: {StatusCode} {GraphErrorCode}")]
    private static partial void LogUnavailable(ILogger logger, string operation, int statusCode, string? graphErrorCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Microsoft Graph could not be reached for the {Operation}")]
    private static partial void LogUnreachable(ILogger logger, Exception exception, string operation);

    private sealed record AccountsPage(IReadOnlyList<GraphAccount>? Value, [property: JsonPropertyName("@odata.nextLink")] string? NextLink);

    private sealed record GraphAccount(string? Id, bool? AccountEnabled);
}

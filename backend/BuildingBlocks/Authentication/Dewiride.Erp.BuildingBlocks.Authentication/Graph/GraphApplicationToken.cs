using System.Net;
using System.Net.Http.Headers;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Logging;
using Microsoft.Identity.Abstractions;
using Microsoft.Identity.Client;
using LogLevel = Microsoft.Extensions.Logging.LogLevel;

namespace Dewiride.Erp.BuildingBlocks.Authentication.Graph;

// The application's own token for Microsoft Graph, acquired with the registration and certificate of the sign-in scheme. Entra
// refusing it (400, 401 or 403 from its token endpoint) is a refusal; Entra unreachable, failing or throttling is unavailable. The
// caller says which error each is to its own callers, and the logs name the caller's operation and the error code only.
internal static partial class GraphApplicationToken
{
    private static readonly AuthorizationHeaderProviderOptions Options = new()
    {
        AcquireTokenOptions = new AcquireTokenOptions { AuthenticationOptionsName = OpenIdConnectDefaults.AuthenticationScheme },
    };

    public static async Task<Result<AuthenticationHeaderValue>> AcquireAsync(
        IAuthorizationHeaderProvider authorizationHeaders,
        ILogger logger,
        string operation,
        Error refused,
        Error unavailable,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(authorizationHeaders);

        try
        {
            var authorization = await authorizationHeaders.CreateAuthorizationHeaderForAppAsync(MicrosoftGraph.ApplicationScope, Options, cancellationToken).ConfigureAwait(false);

            return AuthenticationHeaderValue.Parse(authorization);
        }
        catch (MsalServiceException exception) when (IsRefusal(exception))
        {
            LogRefused(logger, operation, exception.ErrorCode, exception.StatusCode);
            return refused;
        }
        catch (MsalException exception)
        {
            LogUnavailable(logger, operation, exception.ErrorCode);
            return unavailable;
        }
        catch (HttpRequestException exception)
        {
            LogUnreachable(logger, exception, operation);
            return unavailable;
        }
    }

    private static bool IsRefusal(MsalServiceException exception) =>
        exception is not MsalThrottledServiceException && exception.StatusCode is (int)HttpStatusCode.BadRequest or (int)HttpStatusCode.Unauthorized or (int)HttpStatusCode.Forbidden;

    [LoggerMessage(Level = LogLevel.Warning, Message = "Microsoft Entra refused the application token for the {Operation}: {ErrorCode} ({StatusCode})")]
    private static partial void LogRefused(ILogger logger, string operation, string errorCode, int statusCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Microsoft Entra could not issue the application token for the {Operation}: {ErrorCode}")]
    private static partial void LogUnavailable(ILogger logger, string operation, string errorCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Microsoft Entra could not be reached for the application token for the {Operation}")]
    private static partial void LogUnreachable(ILogger logger, Exception exception, string operation);
}

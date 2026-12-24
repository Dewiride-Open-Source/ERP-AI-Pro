using System.Globalization;
using System.Net;
using System.Text;
using Dewiride.Erp.BuildingBlocks.Authentication.Graph;
using Dewiride.Erp.BuildingBlocks.Email;
using Dewiride.Erp.BuildingBlocks.Email.Delivery;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Identity.Client;
using Polly.Timeout;
using LogLevel = Microsoft.Extensions.Logging.LogLevel;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Authentication.Graph;

public sealed class GraphEmailTransportTests
{
    private static readonly OutgoingEmail Email = new(
        EmailMessageId.Create(),
        new EmailSender("Example ERP", "erp@example.com"),
        [new EmailRecipient("Asha Rao", "asha@example.com"), new EmailRecipient("Ben Thomas", "ben@example.com")],
        "A sample needs you",
        "Please look at it.",
        [new OutgoingAttachment("notes.pdf", "application/pdf", "%PDF-1.7"u8.ToArray())]);

    private readonly FakeLogger<GraphEmailTransport> _logger = new();

    public static TheoryData<Exception> UnavailableEntra => new()
    {
        new MsalServiceException("temporarily_unavailable", "Entra is unavailable.", 503),
        new MsalThrottledServiceException(new MsalServiceException("throttled", "Too many requests.", 400)),
        new MsalClientException("certificate_unavailable", "The certificate could not be loaded."),
        new HttpRequestException("No such host is known."),
    };

    public static TheoryData<Exception> UnreachableGraph => new()
    {
        new HttpRequestException("No such host is known."),
        new TimeoutRejectedException(),
        new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout."),
    };

    [Fact]
    public void Delivery_IsMicrosoft365() =>
        Assert.Equal(EmailDelivery.Microsoft365, Transport(Taking()).Delivery);

    [Fact]
    public async Task SendAsync_EmailToTwoPeopleWithAFile_PostsItFromTheMailboxWithTheApplicationsToken()
    {
        const string expected = """
            {"message":{"subject":"A sample needs you","body":{"contentType":"HTML","content":"Please look at it."},
            "toRecipients":[{"emailAddress":{"address":"asha@example.com","name":"Asha Rao"}},{"emailAddress":{"address":"ben@example.com","name":"Ben Thomas"}}],
            "attachments":[{"@odata.type":"#microsoft.graph.fileAttachment","name":"notes.pdf","contentType":"application/pdf","contentBytes":"JVBERi0xLjc="}]},"saveToSentItems":false}
            """;
        var graph = Taking();
        var headers = new StubApplicationHeaders();

        var sent = await Transport(graph, headers).SendAsync(Email, TestContext.Current.CancellationToken);

        Assert.True(sent.IsSuccess);
        var request = Assert.Single(graph.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://graph.microsoft.com/v1.0/users/erp%40example.com/sendMail", request.Address.AbsoluteUri);
        Assert.Equal("application/json", request.ContentType);
        Assert.Equal(expected.ReplaceLineEndings(string.Empty), request.Body);
        Assert.Equal(request.Body!.Length, request.ContentLength);
        Assert.Equal(StubApplicationHeaders.AuthorizationHeader, request.Authorization);
        Assert.Equal(MicrosoftGraph.ApplicationScope, headers.Scope);
        Assert.Equal(OpenIdConnectDefaults.AuthenticationScheme, headers.Options?.AcquireTokenOptions.AuthenticationOptionsName);
        Assert.Empty(_logger.Collector.GetSnapshot());
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "email.sender-refused", ErrorKind.Unavailable)]
    [InlineData(HttpStatusCode.Forbidden, "email.sender-refused", ErrorKind.Unavailable)]
    [InlineData(HttpStatusCode.NotFound, "email.sender-unknown", ErrorKind.Unavailable)]
    [InlineData(HttpStatusCode.RequestTimeout, "email.service-unavailable", ErrorKind.Unavailable)]
    [InlineData(HttpStatusCode.TooManyRequests, "email.service-unavailable", ErrorKind.Unavailable)]
    [InlineData(HttpStatusCode.InternalServerError, "email.service-unavailable", ErrorKind.Unavailable)]
    [InlineData(HttpStatusCode.ServiceUnavailable, "email.service-unavailable", ErrorKind.Unavailable)]
    [InlineData(HttpStatusCode.GatewayTimeout, "email.service-unavailable", ErrorKind.Unavailable)]
    [InlineData(HttpStatusCode.BadRequest, "email.rejected", ErrorKind.Failure)]
    [InlineData(HttpStatusCode.UnprocessableEntity, "email.rejected", ErrorKind.Failure)]
    [InlineData(HttpStatusCode.RequestEntityTooLarge, "email.too-large", ErrorKind.Failure)]
    public async Task SendAsync_GraphDoesNotTakeTheEmail_AnswersWhetherItMayBeTriedAgainAndLogsTheEmailByItsId(HttpStatusCode status, string code, ErrorKind kind)
    {
        var graph = new StubGraph(_ => new HttpResponseMessage(status)
        {
            Content = new StringContent("""{"error":{"code":"Sample_Code","message":"asha@example.com could not be reached."}}""", Encoding.UTF8, "application/json"),
        });

        var sent = await Transport(graph).SendAsync(Email, TestContext.Current.CancellationToken);

        Assert.Equal((code, kind), (sent.Error?.Code, sent.Error?.Kind));
        var record = Assert.Single(_logger.Collector.GetSnapshot());
        Assert.Equal(LogLevel.Warning, record.Level);
        Assert.Contains(Email.Id.Value.ToString("D"), record.Message, StringComparison.Ordinal);
        Assert.Contains($"{((int)status).ToString(CultureInfo.InvariantCulture)} Sample_Code", record.Message, StringComparison.Ordinal);
        AssertNamesNobody(record);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, "email.sender-refused")]
    [InlineData(HttpStatusCode.BadGateway, "email.service-unavailable")]
    public async Task SendAsync_AnswerThatIsNotGraphs_AnswersByItsStatus(HttpStatusCode status, string code)
    {
        var graph = new StubGraph(_ => new HttpResponseMessage(status) { Content = new StringContent("<html><body>Sorry</body></html>", Encoding.UTF8, "text/html") });

        var sent = await Transport(graph).SendAsync(Email, TestContext.Current.CancellationToken);

        Assert.Equal(code, sent.Error?.Code);
    }

    [Theory]
    [InlineData(400, "unauthorized_client")]
    [InlineData(401, "invalid_client")]
    [InlineData(403, "access_denied")]
    public async Task SendAsync_EntraRefusesTheApplicationsToken_AnswersThatTheSenderIsRefusedWithoutAskingGraph(int status, string errorCode)
    {
        var graph = Taking();
        var headers = new StubApplicationHeaders(new MsalServiceException(errorCode, "AADSTS700027: The certificate has expired.", status));

        var sent = await Transport(graph, headers).SendAsync(Email, TestContext.Current.CancellationToken);

        Assert.Equal(EmailErrors.SenderRefused, sent.Error);
        Assert.Empty(graph.Requests);
        var record = Assert.Single(_logger.Collector.GetSnapshot());
        Assert.Contains(errorCode, record.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("AADSTS700027", record.Message, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(UnavailableEntra))]
    public async Task SendAsync_EntraCannotIssueTheToken_AnswersThatTheEmailMayBeTriedAgain(Exception failure)
    {
        var graph = Taking();

        var sent = await Transport(graph, new StubApplicationHeaders(failure)).SendAsync(Email, TestContext.Current.CancellationToken);

        Assert.Equal(EmailErrors.ServiceUnavailable, sent.Error);
        Assert.Empty(graph.Requests);
    }

    [Theory]
    [MemberData(nameof(UnreachableGraph))]
    public async Task SendAsync_GraphCannotBeReached_AnswersThatTheEmailMayBeTriedAgain(Exception failure)
    {
        var sent = await Transport(new StubGraph(_ => throw failure)).SendAsync(Email, TestContext.Current.CancellationToken);

        Assert.Equal(EmailErrors.ServiceUnavailable, sent.Error);
        AssertNamesNobody(Assert.Single(_logger.Collector.GetSnapshot()));
    }

    [Fact]
    public async Task SendAsync_AttemptAbandoned_Throws()
    {
        using var abandoned = new CancellationTokenSource();
        await abandoned.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Transport(Taking()).SendAsync(Email, abandoned.Token));
    }

    private static StubGraph Taking() => new(_ => new HttpResponseMessage(HttpStatusCode.Accepted));

    private static void AssertNamesNobody(FakeLogRecord record)
    {
        Assert.DoesNotContain("example.com", record.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Asha", record.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(Email.Subject, record.Message, StringComparison.OrdinalIgnoreCase);
    }

    private GraphEmailTransport Transport(StubGraph graph, StubApplicationHeaders? headers = null)
    {
#pragma warning disable CA2000 // The transport owns the client for the test, as the HTTP client factory's typed client does.
        var client = new HttpClient(graph) { BaseAddress = MicrosoftGraph.BaseAddress };
#pragma warning restore CA2000

        return new GraphEmailTransport(client, headers ?? new StubApplicationHeaders(), _logger);
    }
}

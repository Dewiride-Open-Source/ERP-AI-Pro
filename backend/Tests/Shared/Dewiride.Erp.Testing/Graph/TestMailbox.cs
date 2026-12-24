using System.Collections.Concurrent;
using System.Net;
using System.Text.Json.Serialization;
using Dewiride.Erp.BuildingBlocks.Authentication.Graph;
using Dewiride.Erp.BuildingBlocks.Email.Delivery;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.Testing.Authentication;

namespace Dewiride.Erp.Testing.Graph;

// Every test host sends its emails here instead of to Microsoft Graph. It takes an email the way Graph's sendMail does: with an
// application token the test token endpoint issued and from the one mailbox the test hosts send from, refusing any other as Exchange
// Online refuses an application a mailbox outside its scope. What it took stays here for the tests to read. A test names the address
// whose emails are answered otherwise, so tests that share a host leave each other's emails alone. Anything else fails the request
// that sent it, so no test host reaches Graph.
public sealed class TestMailbox(TestTokenEndpoint tokenEndpoint)
{
    public const string Address = "erp@example.com";

    public const string Name = "Example ERP";

    public const string AccessDeniedCode = "ErrorAccessDenied";

    private const string FileType = "#microsoft.graph.fileAttachment";

    private static readonly string SendPath = new Uri(MicrosoftGraph.BaseAddress, $"users/{Uri.EscapeDataString(Address)}/sendMail").AbsolutePath;

    private readonly ConcurrentQueue<TestSentEmail> _sent = new();

    private readonly ConcurrentDictionary<string, (HttpStatusCode Status, string Code)> _refusals = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyCollection<TestSentEmail> Sent => _sent;

    public void Refuse(string recipient, HttpStatusCode status, string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recipient);

        _refusals[recipient] = (status, code);
    }

    public void TakeAgain(string recipient)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recipient);

        _refusals.TryRemove(recipient, out _);
    }

    public HttpMessageHandler CreateHandler() => new Handler(this);

    private async Task<HttpResponseMessage> AnswerAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var address = request.RequestUri ?? throw new InvalidOperationException("The API sent Microsoft Graph an email without an address.");
        if (request.Method != HttpMethod.Post || address.Host != MicrosoftGraph.BaseAddress.Host || !address.AbsolutePath.EndsWith("/sendMail", StringComparison.Ordinal) || request.Content is null)
        {
            throw new InvalidOperationException($"The API sent {request.Method} {address.GetLeftPart(UriPartial.Path)} to Microsoft Graph, which the test mailbox does not serve; no test host may reach Graph.");
        }

        if (request.Headers.Authorization is not { Scheme: "Bearer", Parameter: { } accessToken } || tokenEndpoint.ScopeOf(accessToken) is null)
        {
            return TestGraphAnswers.Error(HttpStatusCode.Unauthorized, "InvalidAuthenticationToken");
        }

        if (!tokenEndpoint.IsApplicationToken(accessToken) || address.AbsolutePath != SendPath)
        {
            return TestGraphAnswers.Error(HttpStatusCode.Forbidden, AccessDeniedCode);
        }

        var body = await request.Content.ReadFromJsonAsync<SendMailBody>(cancellationToken).ConfigureAwait(false);
        if (EmailIn(body?.Message) is not { } email)
        {
            return TestGraphAnswers.Error(HttpStatusCode.BadRequest, "RequestBodyRead");
        }

        foreach (var recipient in email.Recipients)
        {
            if (_refusals.TryGetValue(recipient.Address, out var refusal))
            {
                return TestGraphAnswers.Error(refusal.Status, refusal.Code);
            }
        }

        _sent.Enqueue(email);

        return new HttpResponseMessage(HttpStatusCode.Accepted);
    }

    private static TestSentEmail? EmailIn(MessagePart? message)
    {
        if (message is not { Subject: { } subject, Body: { ContentType: "HTML", Content: { } html }, ToRecipients: { Count: > 0 } recipients })
        {
            return null;
        }

        var to = recipients.Select(recipient => recipient.EmailAddress).OfType<AddressPart>().Where(address => address.Address is not null).Select(address => new EmailRecipient(address.Name ?? string.Empty, address.Address!)).ToList();
        var files = (message.Attachments ?? [])
            .Where(file => file is { Type: FileType, Name: not null, ContentType: not null, ContentBytes: not null })
            .Select(file => new OutgoingAttachment(file.Name!, file.ContentType!, file.ContentBytes!))
            .ToList();

        return to.Count == recipients.Count && files.Count == (message.Attachments?.Count ?? 0) ? new TestSentEmail(to, subject, html, files) : null;
    }

    private sealed record SendMailBody(MessagePart? Message);

    private sealed record MessagePart(string? Subject, BodyPart? Body, IReadOnlyList<RecipientPart>? ToRecipients, IReadOnlyList<FilePart>? Attachments);

    private sealed record BodyPart(string? ContentType, string? Content);

    private sealed record RecipientPart(AddressPart? EmailAddress);

    private sealed record AddressPart(string? Address, string? Name);

    private sealed record FilePart([property: JsonPropertyName("@odata.type")] string? Type, string? Name, string? ContentType, byte[]? ContentBytes);

    private sealed class Handler(TestMailbox mailbox) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            mailbox.AnswerAsync(request, cancellationToken);
    }
}

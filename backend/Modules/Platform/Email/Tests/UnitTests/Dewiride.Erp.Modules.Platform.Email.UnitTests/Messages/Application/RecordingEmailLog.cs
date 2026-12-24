using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Log;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.Modules.Platform.Email.UnitTests.Messages.Application;

internal sealed class RecordingEmailLog : IEmailLog
{
    private readonly List<string> _calls = [];

    public EmailDeliveryDetails Delivery { get; init; } = EmailSamples.Delivery;

    public Result<PagedResult<EmailDetails>> Emails { get; init; } = new PagedResult<EmailDetails>([], 1, 50, 0);

    public Result<EmailDetails> Email { get; init; } = EmailErrors.NotFound;

    public Result<EmailDetails> SentAgain { get; init; } = EmailErrors.NotFound;

    public IReadOnlyList<string> Calls => _calls;

    public ListRequest? ReceivedRequest { get; private set; }

    public EmailMessageId? ReceivedId { get; private set; }

    public CancellationToken ReceivedCancellation { get; private set; }

    public EmailDeliveryDetails GetDelivery() => Delivery;

    public Task<Result<PagedResult<EmailDetails>>> ListAsync(ListRequest request, CancellationToken cancellationToken)
    {
        Record(nameof(ListAsync), cancellationToken);
        ReceivedRequest = request;

        return Task.FromResult(Emails);
    }

    public Task<Result<EmailDetails>> GetAsync(EmailMessageId id, CancellationToken cancellationToken)
    {
        Record(nameof(GetAsync), cancellationToken);
        ReceivedId = id;

        return Task.FromResult(Email);
    }

    public Task<Result<EmailDetails>> SendAgainAsync(EmailMessageId id, CancellationToken cancellationToken)
    {
        Record(nameof(SendAgainAsync), cancellationToken);
        ReceivedId = id;

        return Task.FromResult(SentAgain);
    }

    private void Record(string call, CancellationToken cancellationToken)
    {
        _calls.Add(call);
        ReceivedCancellation = cancellationToken;
    }
}

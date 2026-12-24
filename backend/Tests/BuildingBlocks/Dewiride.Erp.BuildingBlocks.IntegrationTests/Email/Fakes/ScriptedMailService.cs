using System.Collections.Concurrent;
using Dewiride.Erp.BuildingBlocks.Email;
using Dewiride.Erp.BuildingBlocks.Email.Delivery;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Email.Fakes;

// A mail service that keeps every email it is given and answers what the test scripts, one answer an email, and takes the email
// once the script has run out.
internal sealed class ScriptedMailService : IEmailTransport
{
    private readonly ConcurrentQueue<Func<Result>> _answers = new();

    public EmailDelivery Delivery => EmailDelivery.Microsoft365;

    public ConcurrentQueue<OutgoingEmail> Given { get; } = new();

    public void AnswerNext(Func<Result> answer) => _answers.Enqueue(answer);

    public void AnswerNext(Result answer) => _answers.Enqueue(() => answer);

    public Task<Result> SendAsync(OutgoingEmail email, CancellationToken cancellationToken)
    {
        Given.Enqueue(email);

        return Task.FromResult(_answers.TryDequeue(out var answer) ? answer() : Result.Success());
    }
}

using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Queueing;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Persistence;

namespace Dewiride.Erp.Modules.Platform.Email.UnitTests.Messages.Application.Commands.SendTestEmail;

internal sealed class RecordingEmails : IEmails
{
    private readonly List<EmailDraft> _drafts = [];

    public bool IsSetUp { get; init; } = true;

    public Result<EmailMessageId> Queued { get; init; } = EmailMessageId.Create();

    public IReadOnlyList<EmailDraft> Drafts => _drafts;

    public Task<Result<EmailMessageId>> QueueAsync(ModuleDbContext context, EmailDraft draft, CancellationToken cancellationToken) =>
        throw new NotSupportedException("A test email belongs to no other change, so it is queued on its own.");

    public Task<Result<EmailMessageId>> QueueAsync(EmailDraft draft, CancellationToken cancellationToken)
    {
        _drafts.Add(draft);

        return Task.FromResult(Queued);
    }
}

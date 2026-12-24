using Dewiride.Erp.BuildingBlocks.Email.Persistence;
using Dewiride.Erp.BuildingBlocks.Jobs;
using Dewiride.Erp.BuildingBlocks.Persistence.Retention;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Dewiride.Erp.BuildingBlocks.Email.Retention;

// An email is kept as long as a finished job run, counted from when it was queued, so it never outlives the run that says what
// became of it. Emails go oldest first in statements of BatchSize, each committed on its own, as the job runs' sweep does.
internal sealed partial class EmailRetentionSweep(
    EmailDbContext context,
    TimeProvider timeProvider,
    IOptions<JobsOptions> options,
    ILogger<EmailRetentionSweep> logger) : IRetentionSweep
{
    public const int BatchSize = 100;

    public async Task SweepAsync(CancellationToken cancellationToken)
    {
        var cutoff = timeProvider.GetUtcNow() - options.Value.FinishedRunRetention;
        var old = context.Messages
            .Where(m => m.QueuedAt < cutoff)
            .OrderBy(m => m.QueuedAt)
            .ThenBy(m => m.Id);
        long total = 0;
        int deleted;
        do
        {
            deleted = await old.Take(BatchSize).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            total += deleted;
        }
        while (deleted == BatchSize);

        LogDeleted(total, cutoff);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Deleted {Count} emails queued before {Cutoff}.")]
    private partial void LogDeleted(long count, DateTimeOffset cutoff);
}

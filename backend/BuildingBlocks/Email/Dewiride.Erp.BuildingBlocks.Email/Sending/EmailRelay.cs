using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Persistence;
using Dewiride.Erp.BuildingBlocks.Jobs.Queue;
using Dewiride.Erp.BuildingBlocks.Jobs.Running;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Dewiride.Erp.BuildingBlocks.Email.Sending;

// Hands committed emails to the job that sends them, at the job runner's poll. It reads the table only when an email was queued,
// or asked for again, in this process since its last pass (Announce), at its first poll after the start, at the poll after a pass
// that failed, and once every FullPassInterval, which finds an email whose process stopped between its commit and the
// announcement. An enqueue under the email's key answers the run an earlier pass made, so a pass that stopped between the enqueue
// and the mark makes no second run.
internal sealed class EmailRelay(IServiceScopeFactory scopes, IJobRunnerSignal runner, TimeProvider timeProvider) : IJobRunSource
{
    public const int BatchSize = 100;

    public const string KeyPrefix = "email:";

    public static readonly TimeSpan FullPassInterval = TimeSpan.FromHours(1);

    private int _due = 1;

    private DateTimeOffset _lastPass = DateTimeOffset.MinValue;

    public static string KeyOf(EmailMessageId id) => $"{KeyPrefix}{id.Value:D}";

    public void Announce()
    {
        Volatile.Write(ref _due, 1);
        runner.Wake();
    }

    public async Task EnqueueDueAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        if (Interlocked.Exchange(ref _due, 0) == 0 && now - _lastPass < FullPassInterval)
        {
            return;
        }

        _lastPass = now;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<EmailDbContext>();
            var queue = scope.ServiceProvider.GetRequiredService<IJobQueue>();
            List<EmailMessageId> page;
            do
            {
                page = await context.Messages
                    .Where(m => m.SentAt == null && m.RunId == null)
                    .OrderBy(m => m.QueuedAt)
                    .ThenBy(m => m.Id)
                    .Select(m => m.Id)
                    .Take(BatchSize)
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false);
                foreach (var id in page)
                {
                    await HandOverAsync(context, queue, id, cancellationToken).ConfigureAwait(false);
                }
            }
            while (page.Count == BatchSize);
        }
        catch
        {
            Volatile.Write(ref _due, 1);
            throw;
        }
    }

    internal async Task HandOverAsync(EmailMessageId id, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        await HandOverAsync(scope.ServiceProvider.GetRequiredService<EmailDbContext>(), scope.ServiceProvider.GetRequiredService<IJobQueue>(), id, cancellationToken).ConfigureAwait(false);
    }

    private static async Task HandOverAsync(EmailDbContext context, IJobQueue queue, EmailMessageId id, CancellationToken cancellationToken)
    {
        var runId = await queue.EnqueueAsync<SendEmailJob, EmailToSend>(new EmailToSend(id.Value), KeyOf(id), cancellationToken).ConfigureAwait(false);
        await context.Messages
            .Where(m => m.Id == id && m.RunId == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(m => m.RunId, runId), cancellationToken)
            .ConfigureAwait(false);
    }
}

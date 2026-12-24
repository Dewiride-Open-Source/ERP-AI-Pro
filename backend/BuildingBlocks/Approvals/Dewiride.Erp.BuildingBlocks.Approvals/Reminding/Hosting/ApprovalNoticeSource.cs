using System.Collections.Concurrent;
using Dewiride.Erp.BuildingBlocks.Approvals.Domain;
using Dewiride.Erp.BuildingBlocks.Approvals.Persistence;
using Dewiride.Erp.BuildingBlocks.Email.Queueing;
using Dewiride.Erp.BuildingBlocks.Jobs.Queue;
using Dewiride.Erp.BuildingBlocks.Jobs.Running;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Dewiride.Erp.BuildingBlocks.Approvals.Reminding.Hosting;

// Turns each step that started to wait into the run that emails its approvers, at the job runner's poll. A step is announced once
// the submission or the decision that started it has committed, and its run is enqueued at the next poll. A full pass reads every
// waiting step, at the first poll after the start, once every FullPassInterval and at the poll after a pass that failed, so a step
// whose process stopped between the commit and the announcement is found too. An enqueue under the step's key answers the run an
// earlier pass made, so a step gets one run however often it is found. While the ERP is not set up to send emails, or approvers are
// not written to, no run is made, because a run uses its step's key up: the first full pass once they are finds the step.
internal sealed class ApprovalNoticeSource(IServiceScopeFactory scopes, IJobRunnerSignal runner, TimeProvider timeProvider) : IJobRunSource
{
    public const string KeyPrefix = "step:";

    public static readonly TimeSpan FullPassInterval = TimeSpan.FromHours(1);

    private readonly ConcurrentQueue<ApprovalStepId> _announced = new();

    private DateTimeOffset _lastFullPass = DateTimeOffset.MinValue;

    public static string KeyOf(ApprovalStepId id) => $"{KeyPrefix}{id.Value:D}";

    public void Announce(ApprovalStepId id)
    {
        _announced.Enqueue(id);
        runner.Wake();
    }

    public async Task EnqueueDueAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var isFullPass = now - _lastFullPass >= FullPassInterval;
        if (!isFullPass && _announced.IsEmpty)
        {
            return;
        }

        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var queue = scope.ServiceProvider.GetRequiredService<IJobQueue>();
            foreach (var id in await FindAsync(scope.ServiceProvider, isFullPass, cancellationToken).ConfigureAwait(false))
            {
                await queue.EnqueueAsync<StepNoticeJob, StepNotice>(new StepNotice(id.Value), KeyOf(id), cancellationToken).ConfigureAwait(false);
            }

            if (isFullPass)
            {
                _lastFullPass = now;
            }
        }
        catch
        {
            _lastFullPass = DateTimeOffset.MinValue;
            throw;
        }
    }

    // The announced steps are taken out before the waiting ones are read: whatever is announced from here on waits for the next poll.
    private async Task<IReadOnlyList<ApprovalStepId>> FindAsync(IServiceProvider services, bool isFullPass, CancellationToken cancellationToken)
    {
        var announced = new List<ApprovalStepId>();
        while (_announced.TryDequeue(out var id))
        {
            announced.Add(id);
        }

        if (!services.GetRequiredService<IEmails>().IsSetUp || !await services.GetRequiredService<IApproverContacts>().AreWrittenToAsync(cancellationToken).ConfigureAwait(false))
        {
            return [];
        }

        return isFullPass
            ? await services.GetRequiredService<ApprovalsDbContext>().Steps
                .Where(step => step.State == ApprovalStepState.Waiting)
                .OrderBy(step => step.StartedAt)
                .Select(step => step.Id)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false)
            : announced;
    }
}

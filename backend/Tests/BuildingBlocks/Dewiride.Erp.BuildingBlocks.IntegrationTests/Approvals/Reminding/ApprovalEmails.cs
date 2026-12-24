using Dewiride.Erp.BuildingBlocks.Application.Actors;
using Dewiride.Erp.BuildingBlocks.Approvals.Domain;
using Dewiride.Erp.BuildingBlocks.Approvals.Reminding;
using Dewiride.Erp.BuildingBlocks.Approvals.Reminding.Hosting;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Persistence;
using Dewiride.Erp.BuildingBlocks.Jobs.Domain;
using Dewiride.Erp.BuildingBlocks.Jobs.Persistence;
using Dewiride.Erp.BuildingBlocks.Jobs.Queue;
using Dewiride.Erp.Testing.Jobs;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Approvals.Reminding;

// What the job runner does with the approvals of a host whose loop does not run, one move at a time: a poll makes the notices'
// runs, and an attempt of a run queues the emails, which stay queued. Every host of the process shares one database, so a full
// poll also makes runs for the steps of the tests that run meanwhile, which nobody runs, and a reminder reads those steps too and
// passes them over, because their approvers have no contact in this host.
internal sealed class ApprovalEmails(ApprovalsDatabase database)
{
    public Task PollAsync() => database.Services.GetRequiredService<ApprovalNoticeSource>().EnqueueDueAsync(TestContext.Current.CancellationToken);

    public async Task<ApprovalStepId> WaitingStepOfAsync(ApprovalRequestId request) =>
        Assert.Single((await database.RequestAsync(request)).Steps, step => step.State == ApprovalStepState.Waiting).Id;

    public Task<List<JobRun>> NoticeRunsOfAsync(ApprovalStepId step)
    {
        var key = ApprovalNoticeSource.KeyOf(step);

        return AsTheErpAsync((services, token) => services.GetRequiredService<JobsDbContext>().Runs.AsNoTracking().Where(run => run.IdempotencyKey == key).ToListAsync(token));
    }

    public async Task<JobRunOutcome> RunNoticeAsync(ApprovalStepId step) => await RunAsync(Assert.Single(await NoticeRunsOfAsync(step)).Id);

    // The notice as its job gives it, without a run.
    public Task NotifyAsync(ApprovalStepId step) =>
        AsTheErpAsync(async (services, token) =>
        {
            await services.GetRequiredService<ApprovalReminders>().NotifyAsync(step, token);

            return true;
        });

    public async Task<JobRunOutcome> RunReminderAsync() =>
        await RunAsync(await AsTheErpAsync((services, token) => services.GetRequiredService<IJobQueue>().EnqueueAsync<DailyReminderJob>($"test:{Guid.CreateVersion7()}", token)));

    public Task<List<EmailMessage>> NoticesOfAsync(ApprovalStepId step)
    {
        var prefix = $"{step.Value:D}:";

        return EmailsAsync(messages => messages.Where(email => email.Kind == ApprovalEmailTexts.StepWaitingKind && email.Key.StartsWith(prefix)));
    }

    public Task<List<EmailMessage>> RemindersOfAsync(Guid person)
    {
        var suffix = $":{person:D}";

        return EmailsAsync(messages => messages.Where(email => email.Kind == ApprovalEmailTexts.DailyReminderKind && email.Key.EndsWith(suffix)));
    }

    private Task<List<EmailMessage>> EmailsAsync(Func<IQueryable<EmailMessage>, IQueryable<EmailMessage>> filter) =>
        AsTheErpAsync((services, token) => filter(services.GetRequiredService<EmailDbContext>().Messages.AsNoTracking()).OrderBy(email => email.QueuedAt).ToListAsync(token));

    private Task<JobRunOutcome> RunAsync(JobRunId run) => new JobRunnerDriver(database.Services).RunAsync(run, TestContext.Current.CancellationToken);

    private Task<T> AsTheErpAsync<T>(Func<IServiceProvider, CancellationToken, Task<T>> action) => database.AsAsync(ActorIds.System, action);
}

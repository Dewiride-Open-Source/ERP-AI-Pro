using Dewiride.Erp.BuildingBlocks.Approvals.Domain;
using Dewiride.Erp.BuildingBlocks.Approvals.Persistence;
using Dewiride.Erp.BuildingBlocks.Approvals.Reminding;
using Dewiride.Erp.BuildingBlocks.Approvals.Reminding.Hosting;
using Dewiride.Erp.BuildingBlocks.Email.Persistence;
using Dewiride.Erp.BuildingBlocks.Jobs.Queue;
using Dewiride.Erp.Testing.Email;
using Dewiride.Erp.Testing.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Dewiride.Erp.Testing.Approvals;

// Emails everyone one request waits for, in a host whose job loop does not run: one attempt of the job of its waiting step's
// notice, then one of the job that sends each email the notice queued.
public sealed class ApprovalEmailDriver(IServiceProvider services)
{
    public async Task NotifyAsync(Guid requestId, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var id = ApprovalRequestId.From(requestId);
        var step = await scope.ServiceProvider.GetRequiredService<ApprovalsDbContext>().Steps
            .Where(waiting => waiting.RequestId == id && waiting.State == ApprovalStepState.Waiting)
            .Select(waiting => waiting.Id)
            .SingleAsync(cancellationToken);
        var run = await scope.ServiceProvider.GetRequiredService<IJobQueue>().EnqueueAsync<StepNoticeJob, StepNotice>(new StepNotice(step.Value), ApprovalNoticeSource.KeyOf(step), cancellationToken);
        await new JobRunnerDriver(services).RunAsync(run, cancellationToken);

        var prefix = $"{step.Value:D}:";
        var emails = await scope.ServiceProvider.GetRequiredService<EmailDbContext>().Messages
            .Where(email => email.Kind == ApprovalEmailTexts.StepWaitingKind && email.Key.StartsWith(prefix))
            .Select(email => email.Id)
            .ToListAsync(cancellationToken);
        foreach (var email in emails)
        {
            await new EmailDriver(services).SendAsync(email, cancellationToken);
        }
    }
}

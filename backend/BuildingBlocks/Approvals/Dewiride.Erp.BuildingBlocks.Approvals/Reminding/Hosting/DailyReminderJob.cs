using Dewiride.Erp.BuildingBlocks.Jobs.Definitions;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.BuildingBlocks.Approvals.Reminding.Hosting;

internal sealed class DailyReminderJob(ApprovalReminders reminders) : IJob
{
    public static JobDefinition Definition { get; } = new(
        "platform.approvals.daily-reminder",
        "Remind approvers of due requests",
        "Emails each person whose decision on a request is due today or late one list of those requests.",
        JobRetryPolicy.Default,
        TimeSpan.FromMinutes(10));

    public async Task<Result> RunAsync(JobContext context, CancellationToken cancellationToken)
    {
        await reminders.RemindAsync(cancellationToken).ConfigureAwait(false);

        return Result.Success();
    }
}

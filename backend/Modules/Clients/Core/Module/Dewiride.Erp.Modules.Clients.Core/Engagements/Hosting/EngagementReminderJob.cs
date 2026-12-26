using Dewiride.Erp.BuildingBlocks.Jobs.Definitions;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Application.Reminding;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Hosting;

internal sealed class EngagementReminderJob(EngagementReminders reminders) : IJob
{
    public static JobDefinition Definition { get; } = new(
        "clients.core.engagement-reminder",
        "Remind of contracts that end",
        "Emails the person responsible for a contract with a client once, as many days before its last day as the contract says.",
        JobRetryPolicy.Default,
        TimeSpan.FromMinutes(10));

    public async Task<Result> RunAsync(JobContext context, CancellationToken cancellationToken)
    {
        await reminders.RemindAsync(cancellationToken).ConfigureAwait(false);

        return Result.Success();
    }
}

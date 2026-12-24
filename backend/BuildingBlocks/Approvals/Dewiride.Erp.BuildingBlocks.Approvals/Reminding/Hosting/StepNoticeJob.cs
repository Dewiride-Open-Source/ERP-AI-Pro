using Dewiride.Erp.BuildingBlocks.Approvals.Domain;
using Dewiride.Erp.BuildingBlocks.Jobs.Definitions;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.BuildingBlocks.Approvals.Reminding.Hosting;

internal sealed class StepNoticeJob(ApprovalReminders reminders) : IJob<StepNotice>
{
    public static JobDefinition Definition { get; } = new(
        "platform.approvals.step-notice",
        "Email approvers about a request",
        "Emails everyone a request for approval has started to wait for, once for each of its steps.",
        JobRetryPolicy.Default,
        TimeSpan.FromMinutes(2));

    public async Task<Result> RunAsync(StepNotice payload, JobContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(payload);

        await reminders.NotifyAsync(ApprovalStepId.From(payload.StepId), cancellationToken).ConfigureAwait(false);

        return Result.Success();
    }
}

namespace Dewiride.Erp.BuildingBlocks.Approvals.Reminding.Hosting;

// Bound without validation: the scheduler reads the schedule at every poll, so a refreshed value applies without a restart, and a
// missing or invalid one stops only the morning's reminder, which the jobs page shows, never the API's start. The schedule has no
// default here, because App Configuration holds it.
internal sealed class ApprovalRemindingOptions
{
    public const string SectionName = "Erp:Platform:Approvals";

    public string ReminderSchedule { get; set; } = string.Empty;
}

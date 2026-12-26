namespace Dewiride.Erp.Testing.Jobs;

// The schedules App Configuration is seeded with for the product's recurring jobs. A test host reads no App Configuration, so a
// host whose jobs page shows them is given them here.
public static class SeededSchedules
{
    public const string AccountCheck = "30 0 * * *";

    public const string ApprovalReminder = "0 9 * * 1-5";

    public const string EngagementReminder = "0 9 * * *";

    public static TFactory WithSeededSchedules<TEntryPoint, TFactory>(this ApiFactory<TEntryPoint, TFactory> factory)
        where TEntryPoint : class
        where TFactory : ApiFactory<TEntryPoint, TFactory>
    {
        ArgumentNullException.ThrowIfNull(factory);

        return factory
            .WithConfiguration("Erp:Identity:Users:AccountCheckSchedule", AccountCheck)
            .WithConfiguration("Erp:Platform:Approvals:ReminderSchedule", ApprovalReminder)
            .WithConfiguration("Erp:Clients:Core:EngagementReminderSchedule", EngagementReminder);
    }
}

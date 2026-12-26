using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Jobs;

namespace Dewiride.Erp.Host.Api.IntegrationTests.Jobs;

public sealed class SeededSchedulesTests
{
    private static readonly IConfiguration Seed = new ConfigurationBuilder().AddJsonFile(RepositoryPaths.Combine("infra", "appconfig", "defaults.json")).Build();

    [Theory]
    [InlineData("Erp:Identity:Users:AccountCheckSchedule", SeededSchedules.AccountCheck)]
    [InlineData("Erp:Platform:Approvals:ReminderSchedule", SeededSchedules.ApprovalReminder)]
    [InlineData("Erp:Clients:Core:EngagementReminderSchedule", SeededSchedules.EngagementReminder)]
    public void Schedule_OfEachRecurringJob_IsTheOneAppConfigurationIsSeededWith(string key, string schedule) =>
        Assert.Equal(schedule, Seed[key]);
}

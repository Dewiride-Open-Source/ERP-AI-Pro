using Dewiride.Erp.BuildingBlocks.Email.Sending;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Email.Sending;

public sealed class SendEmailJobTests
{
    [Fact]
    public void Definition_MailServiceDownForHours_KeepsTryingForAboutSixHours()
    {
        var retry = SendEmailJob.Definition.Retry;

        var waited = Enumerable.Range(1, retry.MaxAttempts - 1).Aggregate(TimeSpan.Zero, (total, failures) => total + retry.DelayAfter(failures));

        Assert.InRange(waited, TimeSpan.FromHours(6), TimeSpan.FromHours(6.5));
    }

    [Fact]
    public void Definition_OneAttempt_OutlastsASlowMailServiceButNotAStuckOne()
    {
        Assert.InRange(SendEmailJob.Definition.AttemptTimeout, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5));
    }
}

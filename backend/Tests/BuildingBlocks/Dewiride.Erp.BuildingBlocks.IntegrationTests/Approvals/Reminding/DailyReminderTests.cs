using Dewiride.Erp.BuildingBlocks.Approvals.Domain;
using Dewiride.Erp.BuildingBlocks.Approvals.Reminding;
using Dewiride.Erp.BuildingBlocks.Approvals.Routing;
using Dewiride.Erp.BuildingBlocks.Email;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.IntegrationTests.Email;
using Dewiride.Erp.BuildingBlocks.Jobs.Domain;
using Dewiride.Erp.BuildingBlocks.Kernel.Access;
using static Dewiride.Erp.BuildingBlocks.IntegrationTests.Approvals.ApprovalsDatabase;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Approvals.Reminding;

// A request submitted on Friday 27 November is due by the end of Tuesday 1 December, and one submitted on a later day two
// working days after it.
[Collection(EmailHolders.Name)]
public sealed class DailyReminderTests
{
    [Fact]
    public async Task RunAsync_RequestsLateAndDueToday_EmailsOneListWithTheMostOverdueFirst()
    {
        await using var database = await CreateAsync(EmailDelivery.Microsoft365);
        var emails = new ApprovalEmails(database);
        var asker = NewPerson();
        database.People.Name(asker, "Asha Rao");
        var manager = database.Contacts.Add("Meera Nair", "meera@example.com");
        database.Managers.Set(asker, new ReportingManager(manager.ObjectId, IsActive: true));
        await SubmitAsync(database, asker, "Train to Pune");
        database.Clock.Advance(TimeSpan.FromDays(3));
        var dueToday = await SubmitAsync(database, asker, "Hotel in Pune");
        database.Clock.Advance(TimeSpan.FromDays(2));
        await SubmitAsync(database, asker, "Lunch in Pune");

        var outcome = await emails.RunReminderAsync();

        Assert.Equal((JobRunStatus.Succeeded, (string?)null), (outcome.Status, outcome.ErrorCode));
        var reminder = Assert.Single(await emails.RemindersOfAsync(manager.ObjectId));
        Assert.Equal(("2 requests need your decision today", $"2026-12-02:{manager.ObjectId}"), (reminder.Subject, reminder.Key));
        Assert.Equal([new EmailRecipient(manager.DisplayName, manager.WorkEmail)], reminder.Recipients);
        var html = reminder.Html![reminder.Html!.IndexOf("</h1>", StringComparison.Ordinal)..];
        var shown = new[]
        {
            "Claim approval: Train to Pune",
            "Asked by Asha Rao. Was due by the end of Tuesday, 1 December 2026.",
            "Claim approval: Hotel in Pune",
            "Asked by Asha Rao. Due by the end of today.",
            "1 more request waits for you and is not due yet.",
        };
        Assert.Equal(shown, shown.OrderBy(text => html.IndexOf(text, StringComparison.Ordinal)));
        Assert.All(shown, text => Assert.Contains(text, html, StringComparison.Ordinal));
        Assert.Contains($"{EmailsDatabase.WebOrigin}/platform/approvals/requests/{dueToday.Value}", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Lunch in Pune", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RunAsync_RequestsNotDueYet_EmailsNobody()
    {
        await using var database = await CreateAsync(EmailDelivery.Microsoft365);
        var emails = new ApprovalEmails(database);
        var (asker, manager) = await AskedOfAManagerAsync(database);
        database.Clock.Advance(TimeSpan.FromDays(3));

        await emails.RunReminderAsync();
        var beforeTheLastDay = await emails.RemindersOfAsync(manager.ObjectId);
        database.Clock.Advance(TimeSpan.FromDays(1));
        await emails.RunReminderAsync();

        Assert.Empty(beforeTheLastDay);
        Assert.Single(await emails.RemindersOfAsync(manager.ObjectId));
        Assert.Empty(await emails.RemindersOfAsync(asker));
    }

    [Fact]
    public async Task RunAsync_TwiceInOneDay_EmailsOnceAndAgainTheNextDay()
    {
        await using var database = await CreateAsync(EmailDelivery.Microsoft365);
        var emails = new ApprovalEmails(database);
        var (_, manager) = await AskedOfAManagerAsync(database);
        database.Clock.Advance(TimeSpan.FromDays(4));

        await emails.RunReminderAsync();
        database.Clock.Advance(TimeSpan.FromHours(1));
        await emails.RunReminderAsync();
        database.Clock.Advance(TimeSpan.FromDays(1));
        await emails.RunReminderAsync();

        Assert.Equal([$"2026-12-01:{manager.ObjectId}", $"2026-12-02:{manager.ObjectId}"], (await emails.RemindersOfAsync(manager.ObjectId)).Select(reminder => reminder.Key));
    }

    [Fact]
    public async Task RunAsync_RequestThatWaitsForARole_EmailsEveryHolderButTheOneWhoAskedForIt()
    {
        await using var database = await CreateAsync(EmailDelivery.Microsoft365);
        var emails = new ApprovalEmails(database);
        var asker = database.Contacts.Add("Asha Rao", "asha@example.com", ErpRole.Finance);
        var others = new[] { database.Contacts.Add("Vikram Shah", "vikram@example.com", ErpRole.Finance), database.Contacts.Add("Anil Verma", "anil@example.com", ErpRole.Finance) };
        await database.SubmittedClaimAsync(database.FinanceKind, asker.ObjectId);
        database.Clock.Advance(TimeSpan.FromDays(4));

        await emails.RunReminderAsync();

        Assert.Empty(await emails.RemindersOfAsync(asker.ObjectId));
        foreach (var other in others)
        {
            Assert.Equal("1 request needs your decision today", Assert.Single(await emails.RemindersOfAsync(other.ObjectId)).Subject);
        }
    }

    [Fact]
    public async Task RunAsync_RequestOfAKindThisReleaseDoesNotDeclare_IsLeftOut()
    {
        await using var database = await CreateAsync(EmailDelivery.Microsoft365);
        await using var earlierRelease = await CreateAsync(EmailDelivery.Microsoft365);
        var emails = new ApprovalEmails(database);
        var (asker, manager) = await AskedOfAManagerAsync(database);
        earlierRelease.Managers.Set(asker, new ReportingManager(manager.ObjectId, IsActive: true));
        await earlierRelease.SubmittedClaimAsync(earlierRelease.ManagerKind, asker);
        database.Clock.Advance(TimeSpan.FromDays(4));

        await emails.RunReminderAsync();

        Assert.Equal("1 request needs your decision today", Assert.Single(await emails.RemindersOfAsync(manager.ObjectId)).Subject);
    }

    [Theory]
    [InlineData(EmailDelivery.None, true)]
    [InlineData(EmailDelivery.Microsoft365, false)]
    public async Task RunAsync_EmailNotSetUpOrApproversNotWrittenToNow_EmailsNobody(EmailDelivery delivery, bool approversAreWrittenTo)
    {
        await using var database = await CreateAsync(delivery);
        var emails = new ApprovalEmails(database);
        database.Contacts.AreWrittenTo = approversAreWrittenTo;
        var (_, manager) = await AskedOfAManagerAsync(database);
        database.Clock.Advance(TimeSpan.FromDays(4));

        var outcome = await emails.RunReminderAsync();

        Assert.Equal(JobRunStatus.Succeeded, outcome.Status);
        Assert.Empty(await emails.RemindersOfAsync(manager.ObjectId));
    }

    private static async Task<(Guid Asker, ApproverContact Manager)> AskedOfAManagerAsync(ApprovalsDatabase database)
    {
        var asker = NewPerson();
        var manager = database.Contacts.Add("Meera Nair", "meera@example.com");
        database.Managers.Set(asker, new ReportingManager(manager.ObjectId, IsActive: true));
        await database.SubmittedClaimAsync(database.ManagerKind, asker);

        return (asker, manager);
    }

    private static async Task<ApprovalRequestId> SubmitAsync(ApprovalsDatabase database, Guid asker, string title) =>
        Assert.NotNull((await database.SubmitClaimAsync(database.ManagerKind, asker, title: title)).Submitted.Value.RequestId);
}

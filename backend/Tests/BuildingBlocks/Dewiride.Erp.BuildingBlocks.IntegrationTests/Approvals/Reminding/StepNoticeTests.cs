using Dewiride.Erp.BuildingBlocks.Approvals.Deciding;
using Dewiride.Erp.BuildingBlocks.Approvals.Domain;
using Dewiride.Erp.BuildingBlocks.Approvals.Reminding;
using Dewiride.Erp.BuildingBlocks.Approvals.Reminding.Hosting;
using Dewiride.Erp.BuildingBlocks.Approvals.Routing;
using Dewiride.Erp.BuildingBlocks.Email;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.IntegrationTests.Approvals.Sample;
using Dewiride.Erp.BuildingBlocks.IntegrationTests.Email;
using Dewiride.Erp.BuildingBlocks.Jobs.Domain;
using Dewiride.Erp.BuildingBlocks.Jobs.Persistence;
using Dewiride.Erp.BuildingBlocks.Jobs.Queue;
using Dewiride.Erp.BuildingBlocks.Kernel.Access;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Microsoft.EntityFrameworkCore;
using static Dewiride.Erp.BuildingBlocks.IntegrationTests.Approvals.ApprovalsDatabase;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Approvals.Reminding;

[Collection(EmailHolders.Name)]
public sealed class StepNoticeTests
{
    [Fact]
    public async Task EnqueueDueAsync_SubmittedRequest_EmailsTheManagerItWaitsForOnce()
    {
        await using var database = await CreateAsync(EmailDelivery.Microsoft365);
        var emails = new ApprovalEmails(database);
        var asker = NewPerson();
        database.People.Name(asker, "Asha Rao");
        var manager = ManagerOf(database, asker);
        await emails.PollAsync();
        var (_, request) = await database.SubmittedClaimAsync(database.ManagerKind, asker);
        var step = await emails.WaitingStepOfAsync(request);

        await emails.PollAsync();
        var outcome = await emails.RunNoticeAsync(step);
        await emails.PollAsync();
        await emails.NotifyAsync(step);

        Assert.Equal((JobRunStatus.Succeeded, (string?)null), (outcome.Status, outcome.ErrorCode));
        Assert.Single(await emails.NoticeRunsOfAsync(step));
        var notice = Assert.Single(await emails.NoticesOfAsync(step));
        Assert.Equal("Approval needed: Claim approval (Taxi to the client's office)", notice.Subject);
        Assert.Equal([new EmailRecipient(manager.DisplayName, manager.WorkEmail)], notice.Recipients);
        foreach (var text in new[] { "Asha Rao", "By the end of Tuesday, 1 December 2026", $"{EmailsDatabase.WebOrigin}/platform/approvals/requests/{request.Value}" })
        {
            Assert.Contains(text, notice.Html, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task EnqueueDueAsync_FirstOfTwoStepsApproved_EmailsEveryHolderOfTheNextRoleAlone()
    {
        await using var database = await CreateAsync(EmailDelivery.Microsoft365);
        var emails = new ApprovalEmails(database);
        var asker = NewPerson();
        var manager = ManagerOf(database, asker);
        var accountants = new[] { database.Contacts.Add("Vikram Shah", "vikram@example.com", ErpRole.Finance), database.Contacts.Add("Anil Verma", "anil@example.com", ErpRole.Finance) };
        await emails.PollAsync();
        var (_, request) = await database.SubmittedClaimAsync(database.ChainKind, asker);
        var first = await emails.WaitingStepOfAsync(request);
        Assert.True((await database.DecideAsync(request, ApprovalDecision.Approve, Caller(manager.ObjectId))).IsSuccess);
        var second = await emails.WaitingStepOfAsync(request);

        await emails.PollAsync();
        await emails.RunNoticeAsync(first);
        await emails.RunNoticeAsync(second);

        Assert.Empty(await emails.NoticesOfAsync(first));
        var notices = await emails.NoticesOfAsync(second);
        Assert.Equal(accountants.Select(accountant => accountant.WorkEmail).Order(StringComparer.Ordinal), notices.Select(notice => Assert.Single(notice.Recipients).Address).Order(StringComparer.Ordinal));
        Assert.All(notices, notice => Assert.Contains("This step waits for Finance.", notice.Html, StringComparison.Ordinal));
    }

    [Fact]
    public async Task RunAsync_RequestDecidedBeforeTheRun_EmailsNobody()
    {
        await using var database = await CreateAsync(EmailDelivery.Microsoft365);
        var emails = new ApprovalEmails(database);
        var asker = NewPerson();
        var manager = ManagerOf(database, asker);
        var (_, request) = await database.SubmittedClaimAsync(database.ManagerKind, asker);
        var step = await emails.WaitingStepOfAsync(request);
        await emails.PollAsync();
        Assert.True((await database.DecideAsync(request, ApprovalDecision.Approve, Caller(manager.ObjectId))).IsSuccess);

        var outcome = await emails.RunNoticeAsync(step);

        Assert.Equal(JobRunStatus.Succeeded, outcome.Status);
        Assert.Empty(await emails.NoticesOfAsync(step));
    }

    [Fact]
    public async Task NotifyAsync_ApproverTheErpCannotWriteTo_EmailsTheAdministratorsInTheirPlace()
    {
        await using var database = await CreateAsync(EmailDelivery.Microsoft365);
        var emails = new ApprovalEmails(database);
        var (asker, manager) = (NewPerson(), NewPerson());
        database.People.Name(manager, "Meera Nair");
        database.Managers.Set(asker, new ReportingManager(manager, IsActive: true));
        var administrator = database.Contacts.Add("Vikram Shah", "vikram@example.com", ErpRole.Administrator);
        var (_, request) = await database.SubmittedClaimAsync(database.ManagerKind, asker);
        var step = await emails.WaitingStepOfAsync(request);

        await emails.NotifyAsync(step);

        var notice = Assert.Single(await emails.NoticesOfAsync(step));
        Assert.Equal([new EmailRecipient(administrator.DisplayName, administrator.WorkEmail)], notice.Recipients);
        Assert.Contains("This step waits for Meera Nair, but the ERP cannot reach them by email.", notice.Html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NotifyAsync_OneWorkEmailThatIsNoAddress_LogsThePersonAloneAndEmailsTheOthers()
    {
        await using var database = await CreateAsync(EmailDelivery.Microsoft365);
        var emails = new ApprovalEmails(database);
        var unreachable = database.Contacts.Add("Anil Verma", "anil at example", ErpRole.Finance);
        database.Contacts.Add("Vikram Shah", "vikram@example.com", ErpRole.Finance);
        var (_, request) = await database.SubmittedClaimAsync(database.FinanceKind, NewPerson());
        var step = await emails.WaitingStepOfAsync(request);

        await emails.NotifyAsync(step);

        Assert.Equal("vikram@example.com", Assert.Single(Assert.Single(await emails.NoticesOfAsync(step)).Recipients).Address);
        var warning = Assert.Single(database.Logs.GetSnapshot(), record => record.Category == typeof(ApprovalReminders).FullName);
        Assert.Equal((LogLevel.Warning, $"The platform.approvals.step-waiting email to {unreachable.ObjectId} was not queued: {EmailErrors.RecipientInvalid.Code}"), (warning.Level, warning.Message));
    }

    [Fact]
    public async Task RunAsync_NobodyTheErpCanWriteTo_SucceedsAndSaysSo()
    {
        await using var database = await CreateAsync(EmailDelivery.Microsoft365);
        var emails = new ApprovalEmails(database);
        var (_, request) = await database.SubmittedClaimAsync(database.FinanceKind, NewPerson());
        var step = await emails.WaitingStepOfAsync(request);
        await emails.PollAsync();

        var outcome = await emails.RunNoticeAsync(step);

        Assert.Equal(JobRunStatus.Succeeded, outcome.Status);
        Assert.Empty(await emails.NoticesOfAsync(step));
        var line = Assert.Single(database.Logs.GetSnapshot(), record => record.Category == typeof(ApprovalReminders).FullName);
        Assert.Equal((LogLevel.Information, $"Approval request {request.Value} of {database.FinanceKind.Key} waits for nobody the ERP can write to"), (line.Level, line.Message));
    }

    [Fact]
    public async Task EnqueueDueAsync_RolledBackSubmission_IsNeverAnnounced()
    {
        await using var database = await CreateAsync(EmailDelivery.Microsoft365);
        var emails = new ApprovalEmails(database);
        await emails.PollAsync();
        var asker = NewPerson();
        ApprovalStepId? step = null;

        var refused = await database.RunUnitAsync<string>(asker, async (context, approvals, token) =>
        {
            var submitted = await approvals.SubmitAsync(context, database.FinanceKind.Key, SampleClaimId.Create().Value, asker, token);
            step = Assert.Single(context.ApprovalRequests.Local, request => request.Id == submitted.Value.RequestId).Steps[0].Id;

            return Error.Conflict("sample.refused", "The sample is refused after its request was asked for.");
        });
        await emails.PollAsync();

        Assert.True(refused.IsFailure);
        Assert.Empty(await emails.NoticeRunsOfAsync(Assert.NotNull(step)));
    }

    [Fact]
    public async Task EnqueueDueAsync_EmailNotSetUp_EnqueuesNothingUntilItIs()
    {
        await using var database = await CreateAsync(EmailDelivery.None);
        await using var setUp = await CreateAsync(EmailDelivery.Microsoft365);
        var (emails, emailsSetUp) = (new ApprovalEmails(database), new ApprovalEmails(setUp));
        database.Contacts.Add("Vikram Shah", "vikram@example.com", ErpRole.Finance);
        var (_, request) = await database.SubmittedClaimAsync(database.FinanceKind, NewPerson());
        var step = await emails.WaitingStepOfAsync(request);

        await emails.PollAsync();
        await emails.NotifyAsync(step);
        var before = await emails.NoticeRunsOfAsync(step);
        await emailsSetUp.PollAsync();

        Assert.Empty(before);
        Assert.Empty(await emails.NoticesOfAsync(step));
        Assert.Single(await emails.NoticeRunsOfAsync(step));
    }

    [Fact]
    public async Task EnqueueDueAsync_ApproversNotWrittenToNow_EnqueuesNothingUntilAFullPassFindsThatTheyAre()
    {
        await using var database = await CreateAsync(EmailDelivery.Microsoft365);
        var emails = new ApprovalEmails(database);
        database.Contacts.AreWrittenTo = false;
        await emails.PollAsync();
        var (_, request) = await database.SubmittedClaimAsync(database.FinanceKind, NewPerson());
        var step = await emails.WaitingStepOfAsync(request);

        await emails.PollAsync();
        var before = await emails.NoticeRunsOfAsync(step);
        database.Contacts.AreWrittenTo = true;
        database.Clock.Advance(ApprovalNoticeSource.FullPassInterval);
        await emails.PollAsync();

        Assert.Empty(before);
        Assert.Single(await emails.NoticeRunsOfAsync(step));
    }

    [Fact]
    public async Task NotifyAsync_StepOfAKindThisReleaseDoesNotDeclare_EmailsNobody()
    {
        await using var database = await CreateAsync(EmailDelivery.Microsoft365);
        await using var earlierRelease = await CreateAsync(EmailDelivery.Microsoft365);
        var emails = new ApprovalEmails(database);
        var asker = NewPerson();
        var manager = ManagerOf(database, asker);
        earlierRelease.Managers.Set(asker, new ReportingManager(manager.ObjectId, IsActive: true));
        var (_, request) = await earlierRelease.SubmittedClaimAsync(earlierRelease.ManagerKind, asker);
        var step = await emails.WaitingStepOfAsync(request);

        await emails.NotifyAsync(step);

        Assert.Empty(await emails.NoticesOfAsync(step));
    }

    [Fact]
    public async Task EnqueueDueAsync_StepAnotherProcessStarted_WaitsForTheHourlyFullPassInsteadOfBeingReadAtEveryPoll()
    {
        await using var database = await CreateAsync(EmailDelivery.Microsoft365);
        await using var other = await CreateAsync(EmailDelivery.Microsoft365);
        var emails = new ApprovalEmails(database);
        await emails.PollAsync();
        var (_, request) = await other.SubmittedClaimAsync(other.FinanceKind, NewPerson());
        var step = await emails.WaitingStepOfAsync(request);

        await emails.PollAsync();
        var beforeTheFullPass = await emails.NoticeRunsOfAsync(step);
        database.Clock.Advance(ApprovalNoticeSource.FullPassInterval);
        await emails.PollAsync();

        Assert.Empty(beforeTheFullPass);
        Assert.Single(await emails.NoticeRunsOfAsync(step));
    }

    [Fact]
    public async Task EnqueueDueAsync_PassThatFailed_IsMadeAgainInFullAtTheNextPoll()
    {
        await using var database = await CreateAsync(EmailDelivery.Microsoft365);
        var emails = new ApprovalEmails(database);
        await emails.PollAsync();
        var (_, first) = await database.SubmittedClaimAsync(database.FinanceKind, NewPerson());
        var (_, second) = await database.SubmittedClaimAsync(database.FinanceKind, NewPerson());
        var (failing, following) = (await emails.WaitingStepOfAsync(first), await emails.WaitingStepOfAsync(second));
        var conflicting = await database.AsAsync(NewPerson(), (services, token) => services.GetRequiredService<IJobQueue>().EnqueueAsync<StepNoticeJob, StepNotice>(new StepNotice(Guid.CreateVersion7()), ApprovalNoticeSource.KeyOf(failing), token));
        await Assert.ThrowsAsync<InvalidOperationException>(emails.PollAsync);
        var afterTheFailure = await emails.NoticeRunsOfAsync(following);
        await database.AsAsync(NewPerson(), (services, token) => services.GetRequiredService<JobsDbContext>().Runs.Where(run => run.Id == conflicting).ExecuteUpdateAsync(run => run.SetProperty(r => r.Payload, JobPayloads.Serialize(new StepNotice(failing.Value))), token));

        await emails.PollAsync();

        Assert.Empty(afterTheFailure);
        Assert.Single(await emails.NoticeRunsOfAsync(failing));
        Assert.Single(await emails.NoticeRunsOfAsync(following));
    }

    private static ApproverContact ManagerOf(ApprovalsDatabase database, Guid asker)
    {
        var manager = database.Contacts.Add("Meera Nair", "meera@example.com");
        database.Managers.Set(asker, new ReportingManager(manager.ObjectId, IsActive: true));

        return manager;
    }
}

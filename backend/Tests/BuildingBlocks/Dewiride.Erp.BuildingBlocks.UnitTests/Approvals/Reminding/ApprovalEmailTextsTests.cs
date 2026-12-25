using System.Globalization;
using Dewiride.Erp.BuildingBlocks.Application.Actors;
using Dewiride.Erp.BuildingBlocks.Approvals.Inbox;
using Dewiride.Erp.BuildingBlocks.Approvals.Reminding;
using Dewiride.Erp.BuildingBlocks.Email.Content;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Kernel.Access;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Approvals.Reminding;

public sealed class ApprovalEmailTextsTests
{
    private static readonly DateOnly Wednesday = WaitingSteps.LastDay;

    private static readonly DateOnly Tuesday = Wednesday.AddDays(-1);

    private static readonly Guid Asha = Guid.CreateVersion7();

    private static readonly Guid Ravi = Guid.CreateVersion7();

    private static readonly ApproverContact Meera = new(Guid.CreateVersion7(), "Meera Nair", "meera@example.com");

    [Fact]
    public async Task Notice_StepThatWaitsForThePerson_SaysWhatToDecideAndByWhenAndOpensTheRequest()
    {
        var step = WaitingSteps.ForPerson(Meera.ObjectId, Asha);

        var notice = ApprovalEmailTexts.Notice(step, For(RecipientReason.Approver), WaitingSteps.Kinds, await NamesAsync((step, "BL-0042 from Acme")));

        notice.EnsureWellFormed();
        Assert.Equal(("platform.approvals.step-waiting", $"{step.Id.Value}:{Meera.ObjectId}", "Approval needed: Bill approval (BL-0042 from Acme)"), (notice.Kind, notice.Key, notice.Subject));
        Assert.Equal([new EmailRecipient("Meera Nair", "meera@example.com")], notice.Recipients);
        Assert.Equal(("Approvals", "A request is waiting for your approval"), (notice.Content.Area, notice.Content.Heading));
        Assert.Collection(
            notice.Content.Blocks,
            facts => Assert.Equal(
                [
                    new EmailFact("Kind of request", "Bill approval"),
                    new EmailFact("Record", "BL-0042 from Acme"),
                    new EmailFact("Asked by", "Asha Rao"),
                    new EmailFact("Step", "Manager"),
                    new EmailFact("Due", "By the end of Wednesday, 30 December 2026"),
                ],
                Assert.IsType<EmailFacts>(facts).Facts),
            button => Assert.Equal(new EmailButton("Open the request", $"/platform/approvals/requests/{step.RequestId.Value}"), button),
            note => Assert.Equal(new EmailNote("You get this email because this step waits for you."), note));
    }

    [Fact]
    public async Task Notice_RecordAndPeopleWithoutANameAnyMore_SaysSoInsteadOfShowingAnId()
    {
        var step = WaitingSteps.ForPerson(Meera.ObjectId, requestedFor: Guid.CreateVersion7()) with { SubmittedBy = Guid.CreateVersion7() };

        var notice = ApprovalEmailTexts.Notice(step, For(RecipientReason.Approver), WaitingSteps.Kinds, await NamesAsync());

        Assert.Equal("Approval needed: Bill approval", notice.Subject);
        Assert.Equal(
            [("Kind of request", "Bill approval"), ("Asked by", "An unknown person"), ("Submitted by", "An unknown person"), ("Step", "Manager"), ("Due", "By the end of Wednesday, 30 December 2026")],
            FactsOf(notice.Content));
    }

    [Theory]
    [InlineData(false, "Ravi Kumar")]
    [InlineData(true, "The ERP")]
    public async Task Notice_SubmittedForSomeoneElse_SaysWhoSubmittedIt(bool byTheErp, string expected)
    {
        var step = WaitingSteps.ForPerson(Meera.ObjectId, Asha) with { SubmittedBy = byTheErp ? ActorIds.System : Ravi };

        var notice = ApprovalEmailTexts.Notice(step, For(RecipientReason.Approver), WaitingSteps.Kinds, await NamesAsync((step, "BL-0042 from Acme")));

        Assert.Equal([("Asked by", "Asha Rao"), ("Submitted by", expected)], FactsOf(notice.Content).Skip(2).Take(2));
    }

    [Theory]
    [InlineData(ErpRole.Finance, "Finance")]
    [InlineData(ErpRole.Hr, "HR")]
    [InlineData(ErpRole.Manager, "the managers")]
    [InlineData(ErpRole.Administrator, "the administrators")]
    public async Task Notice_StepThatWaitsForARole_SaysThatTheFirstToDecideSettlesIt(ErpRole role, string named)
    {
        var step = WaitingSteps.ForRole(role, Asha);

        var notice = ApprovalEmailTexts.Notice(step, For(RecipientReason.RoleHolder), WaitingSteps.Kinds, await NamesAsync());

        Assert.Equal(new EmailNote($"This step waits for {named}. Everyone it waits for gets this email, and the first of them to decide settles it."), notice.Content.Blocks[^1]);
    }

    [Fact]
    public async Task Notice_ToAnAdministratorInTheApproversPlace_SaysWhomTheErpCannotReach()
    {
        const string Rest = "but the ERP cannot reach them by email. Every administrator gets this email instead, because an administrator can decide it in their place.";
        var names = await NamesAsync();

        var notes = new[] { WaitingSteps.ForPerson(Ravi, Asha), WaitingSteps.ForPerson(Guid.CreateVersion7(), Asha), WaitingSteps.ForRole(ErpRole.Finance, Asha) }
            .Select(step => ApprovalEmailTexts.Notice(step, For(RecipientReason.InPlaceOfApprover), WaitingSteps.Kinds, names).Content.Blocks[^1]);

        Assert.Equal(
            [new EmailNote($"This step waits for Ravi Kumar, {Rest}"), new EmailNote($"This step waits for an unknown person, {Rest}"), new EmailNote($"This step waits for Finance, {Rest}")],
            notes);
    }

    [Fact]
    public async Task Reminder_RequestsLateAndDueToday_ListsThemAndCountsTheOnesDueLater()
    {
        var late = WaitingSteps.ForPerson(Meera.ObjectId, Ravi, Tuesday);
        var today = WaitingSteps.ForPerson(Meera.ObjectId, Asha, Wednesday);

        var reminder = ApprovalEmailTexts.Reminder(Wednesday, Meera, [late, today], dueLater: 3, WaitingSteps.Kinds, await NamesAsync((late, "BL-0039 from Birla"), (today, "BL-0042 from Acme")));

        reminder.EnsureWellFormed();
        Assert.Equal(("platform.approvals.daily-reminder", $"2026-12-30:{Meera.ObjectId}", "2 requests need your decision today"), (reminder.Kind, reminder.Key, reminder.Subject));
        Assert.Equal([new EmailRecipient("Meera Nair", "meera@example.com")], reminder.Recipients);
        Assert.Equal(("Approvals", "2 requests need your decision today"), (reminder.Content.Area, reminder.Content.Heading));
        Assert.Collection(
            reminder.Content.Blocks,
            list => Assert.Equal(
                [
                    new EmailListItem("Bill approval: BL-0039 from Birla", "Asked by Ravi Kumar. Was due by the end of Tuesday, 29 December 2026.", $"/platform/approvals/requests/{late.RequestId.Value}"),
                    new EmailListItem("Bill approval: BL-0042 from Acme", "Asked by Asha Rao. Due by the end of today.", $"/platform/approvals/requests/{today.RequestId.Value}"),
                ],
                Assert.IsType<EmailList>(list).Items),
            later => Assert.Equal(new EmailParagraph("3 more requests wait for you and are not due yet."), later),
            button => Assert.Equal(new EmailButton("Open Approvals", "/platform/approvals"), button),
            note => Assert.Equal(new EmailNote("You get this email on a working morning when a request that waits for you is due that day or late."), note));
    }

    [Fact]
    public async Task Reminder_OneRequestDueAndNoneLater_SpeaksOfOne()
    {
        var step = WaitingSteps.ForPerson(Meera.ObjectId, requestedFor: Guid.CreateVersion7());

        var reminder = ApprovalEmailTexts.Reminder(Wednesday, Meera, [step], dueLater: 0, WaitingSteps.Kinds, await NamesAsync());

        Assert.Equal("1 request needs your decision today", reminder.Subject);
        Assert.Equal(["Bill approval", "Asked by an unknown person. Due by the end of today."], ItemsOf(reminder.Content).SelectMany(item => new[] { item.Text, item.Detail! }));
        Assert.Empty(reminder.Content.Blocks.OfType<EmailParagraph>());
    }

    [Theory]
    [InlineData(1, 1, "1 more is due today or late.", "1 more request waits for you and is not due yet.")]
    [InlineData(5, 2, "5 more are due today or late.", "2 more requests wait for you and are not due yet.")]
    public async Task Reminder_MoreRequestsDueThanItLists_ListsTheFirstAndCountsTheRest(int unlisted, int dueLater, string dueRest, string laterRest)
    {
        var steps = Enumerable.Range(0, ApprovalEmailTexts.MaxListed + unlisted).Select(_ => WaitingSteps.ForPerson(Meera.ObjectId, Asha)).ToList();
        var names = await NamesAsync([.. steps.Select((step, number) => (step, string.Create(CultureInfo.InvariantCulture, $"BL-{number:0000}")))]);

        var reminder = ApprovalEmailTexts.Reminder(Wednesday, Meera, steps, dueLater, WaitingSteps.Kinds, names);

        Assert.Equal(Enumerable.Range(0, ApprovalEmailTexts.MaxListed).Select(number => string.Create(CultureInfo.InvariantCulture, $"Bill approval: BL-{number:0000}")), ItemsOf(reminder.Content).Select(item => item.Text));
        Assert.Equal([dueRest, laterRest], reminder.Content.Blocks.OfType<EmailParagraph>().Select(paragraph => paragraph.Text));
    }

    private static ApprovalRecipient For(RecipientReason reason) => new(Meera, reason);

    private static IEnumerable<(string Label, string Value)> FactsOf(EmailContent content) => content.Blocks.OfType<EmailFacts>().Single().Facts.Select(fact => (fact.Label, fact.Value));

    private static IReadOnlyList<EmailListItem> ItemsOf(EmailContent content) => content.Blocks.OfType<EmailList>().Single().Items;

    private static Task<ApprovalNames> NamesAsync(params (WaitingStep Step, string Record)[] records) =>
        ApprovalNames.ResolveAsync(
            [.. records.Select(record => (WaitingSteps.SubjectType, record.Step.SubjectId))],
            [Asha, Ravi],
            [new Bills(records.ToDictionary(record => record.Step.SubjectId, record => record.Record))],
            [new People()],
            TestContext.Current.CancellationToken);

    private sealed class Bills(IReadOnlyDictionary<Guid, string> names) : IRecordNames
    {
        public IReadOnlySet<string> EntityTypes { get; } = new HashSet<string>([WaitingSteps.SubjectType], StringComparer.Ordinal);

        public Task<IReadOnlyDictionary<Guid, string>> NamesAsync(string entityType, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) => Task.FromResult(names);
    }

    private sealed class People : IPersonNames
    {
        public Task<IReadOnlyDictionary<Guid, string>> DisplayNamesAsync(IReadOnlyCollection<Guid> objectIds, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<Guid, string>>(new Dictionary<Guid, string> { [Asha] = "Asha Rao", [Ravi] = "Ravi Kumar" });
    }
}

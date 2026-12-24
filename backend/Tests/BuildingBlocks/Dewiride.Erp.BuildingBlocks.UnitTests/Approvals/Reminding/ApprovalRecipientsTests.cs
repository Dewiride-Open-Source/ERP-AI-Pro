using Dewiride.Erp.BuildingBlocks.Approvals.Reminding;
using Dewiride.Erp.BuildingBlocks.Kernel.Access;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Approvals.Reminding;

public sealed class ApprovalRecipientsTests
{
    [Fact]
    public async Task OfAsync_StepThatWaitsForAPerson_IsForThatPersonAlone()
    {
        var contacts = new ScriptedApproverContacts();
        var approver = contacts.Add("Meera Nair", ErpRole.Finance);
        contacts.Add("Vikram Shah", ErpRole.Finance, ErpRole.Administrator);

        var recipients = await RecipientsOfAsync(contacts, WaitingSteps.ForPerson(approver.ObjectId));

        Assert.Equal([new ApprovalRecipient(approver, RecipientReason.Approver)], recipients);
        Assert.Empty(contacts.RolesAsked);
    }

    [Fact]
    public async Task OfAsync_StepThatWaitsForARole_IsForEveryHolderOfIt()
    {
        var contacts = new ScriptedApproverContacts();
        var first = contacts.Add("Meera Nair", ErpRole.Finance);
        contacts.Add("Anil Verma", ErpRole.Hr, ErpRole.Administrator);
        var second = contacts.Add("Vikram Shah", ErpRole.Finance);

        var recipients = await RecipientsOfAsync(contacts, WaitingSteps.ForRole(ErpRole.Finance));

        Assert.Equal([new ApprovalRecipient(first, RecipientReason.RoleHolder), new ApprovalRecipient(second, RecipientReason.RoleHolder)], recipients);
        Assert.Empty(contacts.PeopleAsked);
        Assert.Equal([ErpRole.Finance], contacts.RolesAsked);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OfAsync_HolderWhoAskedForOrSubmittedTheRequest_IsLeftOut(bool asked)
    {
        var contacts = new ScriptedApproverContacts();
        var own = contacts.Add("Asha Rao", ErpRole.Finance);
        var other = contacts.Add("Vikram Shah", ErpRole.Finance);
        var step = WaitingSteps.ForRole(ErpRole.Finance);
        step = asked ? step with { RequestedFor = own.ObjectId } : step with { SubmittedBy = own.ObjectId };

        var recipients = await RecipientsOfAsync(contacts, step);

        Assert.Equal([new ApprovalRecipient(other, RecipientReason.RoleHolder)], recipients);
    }

    [Fact]
    public async Task OfAsync_PersonWithoutAContact_IsForTheAdministratorsInTheirPlace()
    {
        var contacts = new ScriptedApproverContacts();
        contacts.Add("Meera Nair", ErpRole.Finance);
        var administrator = contacts.Add("Vikram Shah", ErpRole.Administrator);

        var recipients = await RecipientsOfAsync(contacts, WaitingSteps.ForPerson(Guid.CreateVersion7()));

        Assert.Equal([new ApprovalRecipient(administrator, RecipientReason.InPlaceOfApprover)], recipients);
    }

    [Fact]
    public async Task OfAsync_OnlyHolderAskedForTheRequestThemselves_IsForTheAdministratorsButNotForThem()
    {
        var contacts = new ScriptedApproverContacts();
        var own = contacts.Add("Asha Rao", ErpRole.Finance, ErpRole.Administrator);
        var administrator = contacts.Add("Vikram Shah", ErpRole.Administrator);

        var recipients = await RecipientsOfAsync(contacts, WaitingSteps.ForRole(ErpRole.Finance, requestedFor: own.ObjectId));

        Assert.Equal([new ApprovalRecipient(administrator, RecipientReason.InPlaceOfApprover)], recipients);
    }

    [Fact]
    public async Task OfAsync_NobodyTheErpCanWriteTo_IsForNobody()
    {
        var recipients = await RecipientsOfAsync(new ScriptedApproverContacts(), WaitingSteps.ForRole(ErpRole.Administrator));

        Assert.Empty(recipients);
    }

    [Fact]
    public async Task OfAsync_SeveralSteps_AsksForThePeopleAndForEachRoleOnce()
    {
        var contacts = new ScriptedApproverContacts();
        var (manager, accountant) = (contacts.Add("Meera Nair"), contacts.Add("Vikram Shah", ErpRole.Finance));
        var steps = new[]
        {
            WaitingSteps.ForPerson(manager.ObjectId),
            WaitingSteps.ForRole(ErpRole.Finance),
            WaitingSteps.ForPerson(manager.ObjectId),
            WaitingSteps.ForPerson(accountant.ObjectId),
            WaitingSteps.ForRole(ErpRole.Finance),
        };

        var recipients = await new ApprovalRecipients(contacts).OfAsync(steps, TestContext.Current.CancellationToken);

        Assert.Equal([manager, accountant, manager, accountant, accountant], steps.Select(step => Assert.Single(recipients[step.Id]).Contact));
        Assert.Equal([manager.ObjectId, accountant.ObjectId], Assert.Single(contacts.PeopleAsked));
        Assert.Equal([ErpRole.Finance], contacts.RolesAsked);
    }

    private static async Task<IReadOnlyList<ApprovalRecipient>> RecipientsOfAsync(ScriptedApproverContacts contacts, WaitingStep step) =>
        (await new ApprovalRecipients(contacts).OfAsync([step], TestContext.Current.CancellationToken))[step.Id];
}

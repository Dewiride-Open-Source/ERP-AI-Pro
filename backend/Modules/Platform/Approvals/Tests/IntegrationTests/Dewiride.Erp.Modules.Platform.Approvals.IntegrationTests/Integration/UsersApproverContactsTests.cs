using Dewiride.Erp.BuildingBlocks.Approvals.Reminding;
using Dewiride.Erp.BuildingBlocks.Kernel.Access;
using Dewiride.Erp.Modules.Platform.Approvals.IntegrationTests.Shared;

namespace Dewiride.Erp.Modules.Platform.Approvals.IntegrationTests.Integration;

public sealed class UsersApproverContactsTests(ApprovalsHost host) : IClassFixture<ApprovalsHost>
{
    [Fact]
    public async Task Contacts_PeopleWhoSignedIn_AreAnsweredByObjectIdAndByTheRolesTheyHold()
    {
        using var accountant = await host.SignInAsync("Asha Rao");
        await host.AssignAsync(accountant, "finance");
        using var administrator = await host.SignInAsync("Ravi Kumar", administrator: true);
        var (asha, ravi) = (new ApproverContact(accountant.ObjectId, "Asha Rao", accountant.WorkEmail), new ApproverContact(administrator.ObjectId, "Ravi Kumar", administrator.WorkEmail));
        await using var scope = host.Factory.Services.CreateAsyncScope();
        var contacts = scope.ServiceProvider.GetRequiredService<IApproverContacts>();

        var named = await contacts.ContactsOfAsync([accountant.ObjectId, administrator.ObjectId, Guid.CreateVersion7()], TestContext.Current.CancellationToken);
        var accountants = await contacts.HoldersOfAsync(ErpRole.Finance, TestContext.Current.CancellationToken);
        var administrators = await contacts.HoldersOfAsync(ErpRole.Administrator, TestContext.Current.CancellationToken);

        Assert.Equal([asha, ravi], named.OrderBy(contact => contact.DisplayName, StringComparer.Ordinal));
        Assert.Contains(asha, accountants);
        Assert.DoesNotContain(ravi, accountants);
        Assert.Contains(ravi, administrators);
        Assert.DoesNotContain(asha, administrators);
    }
}

using Dewiride.Erp.BuildingBlocks.Approvals.Reminding;
using Dewiride.Erp.BuildingBlocks.Kernel.Access;
using Dewiride.Erp.Modules.Identity.Users.Contracts.People;
using Dewiride.Erp.Modules.Platform.Approvals.Integration;

namespace Dewiride.Erp.Modules.Platform.Approvals.UnitTests.Integration;

public sealed class UsersApproverContactsTests
{
    private static readonly PersonContact Meera = new(Guid.CreateVersion7(), "Meera Nair", "meera@example.com");

    [Fact]
    public async Task Contacts_ModuleOn_AreThePeopleTheUsersModuleAnswers()
    {
        var people = new ScriptedPeopleContacts(Meera);
        var contacts = new UsersApproverContacts(people, new FixedFeatures(isOn: true));

        var named = await contacts.ContactsOfAsync([Meera.ObjectId], TestContext.Current.CancellationToken);
        var holders = await contacts.HoldersOfAsync(ErpRole.Finance, TestContext.Current.CancellationToken);

        Assert.All([named, holders], found => Assert.Equal([new ApproverContact(Meera.ObjectId, "Meera Nair", "meera@example.com")], found));
        Assert.Equal([Meera.ObjectId], Assert.Single(people.PeopleAsked));
        Assert.Equal([ErpRole.Finance], people.RolesAsked);
    }

    [Fact]
    public async Task Contacts_ModuleOff_AreNobody()
    {
        var people = new ScriptedPeopleContacts(Meera);
        var contacts = new UsersApproverContacts(people, new FixedFeatures(isOn: false));

        var named = await contacts.ContactsOfAsync([Meera.ObjectId], TestContext.Current.CancellationToken);
        var holders = await contacts.HoldersOfAsync(ErpRole.Finance, TestContext.Current.CancellationToken);

        Assert.All([named, holders], Assert.Empty);
        Assert.Empty(people.PeopleAsked);
        Assert.Empty(people.RolesAsked);
    }
}

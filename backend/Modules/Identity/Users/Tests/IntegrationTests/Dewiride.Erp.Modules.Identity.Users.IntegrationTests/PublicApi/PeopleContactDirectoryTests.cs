using Dewiride.Erp.BuildingBlocks.Kernel.Access;
using Dewiride.Erp.Modules.Identity.Users.Contracts.People;
using Dewiride.Erp.Modules.Identity.Users.IntegrationTests.People.Endpoints;
using Dewiride.Erp.Modules.Identity.Users.People.Domain;
using Dewiride.Erp.Modules.Identity.Users.Persistence;
using Dewiride.Erp.Testing;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Identity.Users.IntegrationTests.PublicApi;

// Every test of the process shares the one database, so a test of the holders of a role looks only for the people it saved.
public sealed class PeopleContactDirectoryTests(ErpApiFactory factory) : IClassFixture<ErpApiFactory>
{
    [Fact]
    public async Task ContactsOfAsync_LinkedActivePeople_AnswersTheirNamesAndWorkEmails()
    {
        var first = SignedIn("Kavya Iyer");
        var second = SignedIn("Rohan Das");
        await SaveAsync(first, second, SignedIn("Nisha Menon"));

        var contacts = await ContactsOfAsync(first.EntraObjectId!.Value, second.EntraObjectId!.Value, first.EntraObjectId!.Value);

        Assert.Equal([ContactOf(first), ContactOf(second)], contacts.OrderBy(contact => contact.DisplayName, StringComparer.Ordinal));
    }

    [Fact]
    public async Task ContactsOfAsync_NobodyAskedFor_IsEmpty()
    {
        Assert.Empty(await ContactsOfAsync());
    }

    [Fact]
    public async Task ContactsOfAsync_DeactivatedDeletedAndUnknownPeople_LeavesThemOut()
    {
        var active = SignedIn("Kavya Iyer");
        var deactivated = SignedIn("Rohan Das");
        deactivated.Deactivate(DeactivationReason.Administrator);
        var deleted = SignedIn("Nisha Menon");
        await SaveAsync(active, deactivated, deleted);
        await DeleteAsync(deleted);

        var contacts = await ContactsOfAsync(active.EntraObjectId!.Value, deactivated.EntraObjectId!.Value, deleted.EntraObjectId!.Value, Guid.CreateVersion7());

        Assert.Equal(ContactOf(active), Assert.Single(contacts));
    }

    [Theory]
    [InlineData(ErpRole.Finance)]
    [InlineData(ErpRole.Hr)]
    [InlineData(ErpRole.Manager)]
    public async Task HoldersOfAsync_RoleTheErpAssigns_AnswersTheActiveLinkedPeopleWhoHoldIt(ErpRole role)
    {
        var holder = SignedIn("Kavya Iyer");
        Assert.True(holder.AssignRoles([role]).IsSuccess);
        var holderOfAll = SignedIn("Rohan Das");
        Assert.True(holderOfAll.AssignRoles([ErpRole.Finance, ErpRole.Hr, ErpRole.Manager]).IsSuccess);
        var holderOfAnother = SignedIn("Nisha Menon");
        Assert.True(holderOfAnother.AssignRoles([role == ErpRole.Finance ? ErpRole.Hr : ErpRole.Finance]).IsSuccess);
        var administrator = SignedIn("Arjun Rao", isAdministrator: true);
        var deactivated = SignedIn("Meera Nair");
        Assert.True(deactivated.AssignRoles([role]).IsSuccess);
        deactivated.Deactivate(DeactivationReason.AccountDisabled);
        var neverSignedIn = User.Register("Ravi Kumar", PeopleApi.UniqueWorkEmail(), null, null, null, [role]).Value;
        await SaveAsync(holder, holderOfAll, holderOfAnother, administrator, deactivated, neverSignedIn);

        var holders = await HoldersAmongAsync(role, holder, holderOfAll, holderOfAnother, administrator, deactivated, neverSignedIn);

        Assert.Equal([ContactOf(holder), ContactOf(holderOfAll)], holders);
    }

    [Fact]
    public async Task HoldersOfAsync_Administrator_AnswersTheActivePeopleWhoseLastSignInHeldIt()
    {
        var administrator = SignedIn("Kavya Iyer", isAdministrator: true);
        var formerAdministrator = SignedIn("Rohan Das", isAdministrator: true);
        Assert.True(formerAdministrator.SignIn(formerAdministrator.EntraObjectId!.Value, formerAdministrator.DisplayName, formerAdministrator.WorkEmail, isAdministrator: false, DateTimeOffset.UnixEpoch).IsSuccess);
        var deactivated = SignedIn("Nisha Menon", isAdministrator: true);
        deactivated.Deactivate(DeactivationReason.Administrator);
        var employee = SignedIn("Arjun Rao");
        await SaveAsync(administrator, formerAdministrator, deactivated, employee);

        var holders = await HoldersAmongAsync(ErpRole.Administrator, administrator, formerAdministrator, deactivated, employee);

        Assert.Equal(ContactOf(administrator), Assert.Single(holders));
    }

    [Fact]
    public async Task HoldersOfAsync_Employee_Throws()
    {
        await using var scope = factory.Services.CreateAsyncScope();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Contacts(scope).HoldersOfAsync(ErpRole.Employee, TestContext.Current.CancellationToken));
    }

    private static User SignedIn(string displayName, bool isAdministrator = false) =>
        User.FirstSignIn(Guid.CreateVersion7(), displayName, PeopleApi.UniqueWorkEmail(), isAdministrator, DateTimeOffset.UnixEpoch).Value;

    private static PersonContact ContactOf(User person) => new(person.EntraObjectId!.Value, person.DisplayName, person.WorkEmail);

    private static IPeopleContacts Contacts(AsyncServiceScope scope) => scope.ServiceProvider.GetRequiredService<IPeopleContacts>();

    private async Task<IReadOnlyList<PersonContact>> ContactsOfAsync(params Guid[] objectIds)
    {
        await using var scope = factory.Services.CreateAsyncScope();

        return await Contacts(scope).ContactsOfAsync(objectIds, TestContext.Current.CancellationToken);
    }

    private async Task<IReadOnlyList<PersonContact>> HoldersAmongAsync(ErpRole role, params User[] people)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var holders = await Contacts(scope).HoldersOfAsync(role, TestContext.Current.CancellationToken);
        var workEmails = people.Select(person => person.WorkEmail).ToHashSet(StringComparer.Ordinal);

        return [.. holders.Where(holder => workEmails.Contains(holder.WorkEmail)).OrderBy(holder => holder.DisplayName, StringComparer.Ordinal)];
    }

    private async Task SaveAsync(params User[] people)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<UsersDbContext>();
        context.Users.AddRange(people);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private async Task DeleteAsync(User person)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<UsersDbContext>();
        context.Users.Remove(await context.Users.SingleAsync(u => u.Id == person.Id, TestContext.Current.CancellationToken));
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }
}

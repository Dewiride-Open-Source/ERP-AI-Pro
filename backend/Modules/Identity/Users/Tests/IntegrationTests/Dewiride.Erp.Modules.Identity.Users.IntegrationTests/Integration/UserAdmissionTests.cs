using Dewiride.Erp.BuildingBlocks.Application.Actors;
using Dewiride.Erp.BuildingBlocks.Kernel.Access;
using Dewiride.Erp.Modules.Identity.Users.IntegrationTests.People.Endpoints;
using Dewiride.Erp.Modules.Identity.Users.People.Domain;
using Dewiride.Erp.Modules.Identity.Users.Persistence;
using Dewiride.Erp.Testing;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Identity.Users.IntegrationTests.Integration;

public sealed class UserAdmissionTests(ErpApiFactory factory) : IClassFixture<ErpApiFactory>
{
    [Fact]
    public async Task AdmitAsync_FirstSignIn_CreatesAnActiveRecordLinkedToTheAccount()
    {
        var person = new SignedInPerson(Guid.CreateVersion7(), "Meera Nair", PeopleApi.UniqueWorkEmail().ToUpperInvariant(), IsAdministrator: false);

        Assert.True(await AdmitAsync(person));

        var user = await RecordOfAsync(person.ObjectId);
        Assert.NotNull(user);
        Assert.Equal("Meera Nair", user.DisplayName);
        Assert.Equal(person.UserName.ToLowerInvariant(), user.WorkEmail);
        Assert.True(user.IsActive);
        Assert.NotNull(user.LastSignedInAt);
    }

    [Fact]
    public async Task AdmitAsync_LaterSignIn_BringsTheNameAndEmailUpToDateOnTheSameRecord()
    {
        var objectId = Guid.CreateVersion7();
        Assert.True(await AdmitAsync(new SignedInPerson(objectId, "Meera", PeopleApi.UniqueWorkEmail(), IsAdministrator: false)));
        var first = await RecordOfAsync(objectId);
        var workEmail = PeopleApi.UniqueWorkEmail();

        Assert.True(await AdmitAsync(new SignedInPerson(objectId, "Meera Nair", workEmail, IsAdministrator: false)));

        var later = await RecordOfAsync(objectId);
        Assert.NotNull(first);
        Assert.NotNull(later);
        Assert.Equal(first.Id, later.Id);
        Assert.Equal("Meera Nair", later.DisplayName);
        Assert.Equal(workEmail, later.WorkEmail);
    }

    [Fact]
    public async Task AdmitAsync_RecordRegisteredWithTheWorkEmail_LinksItInsteadOfCreatingAnother()
    {
        var workEmail = PeopleApi.UniqueWorkEmail();
        var registered = await RegisterAsync(User.Register("Meera", workEmail, "DW-0042", null, null, []).Value);
        var objectId = Guid.CreateVersion7();

        Assert.True(await AdmitAsync(new SignedInPerson(objectId, "Meera Nair", workEmail.ToUpperInvariant(), IsAdministrator: false)));

        var linked = await RecordOfAsync(objectId);
        Assert.NotNull(linked);
        Assert.Equal(registered, linked.Id);
        Assert.Equal("Meera Nair", linked.DisplayName);
        Assert.Equal("DW-0042", linked.EmployeeCode);
    }

    [Fact]
    public async Task AdmitAsync_RecordInvitedWithTheObjectId_LinksItWhateverItsEmail()
    {
        var objectId = Guid.CreateVersion7();
        var registered = await RegisterAsync(User.Invite(objectId, "Meera", PeopleApi.UniqueWorkEmail(), null, null, null, []).Value);
        var workEmail = PeopleApi.UniqueWorkEmail();

        Assert.True(await AdmitAsync(new SignedInPerson(objectId, "Meera Nair", workEmail, IsAdministrator: false)));

        var linked = await RecordOfAsync(objectId);
        Assert.NotNull(linked);
        Assert.Equal(registered, linked.Id);
        Assert.Equal(workEmail, linked.WorkEmail);
    }

    [Fact]
    public async Task AdmitAsync_AnotherAccountWithTheWorkEmailOfALinkedRecord_StartsARecordOfItsOwn()
    {
        var workEmail = PeopleApi.UniqueWorkEmail();
        var leaver = Guid.CreateVersion7();
        var joiner = Guid.CreateVersion7();
        Assert.True(await AdmitAsync(new SignedInPerson(leaver, "Meera Nair", workEmail, IsAdministrator: false)));

        Assert.True(await AdmitAsync(new SignedInPerson(joiner, "Meera Iyer", workEmail, IsAdministrator: false)));

        var first = await RecordOfAsync(leaver);
        var second = await RecordOfAsync(joiner);
        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(workEmail, second.WorkEmail);
    }

    [Fact]
    public async Task AdmitAsync_DeactivatedRecord_RefusesAndLeavesTheRecordAsItWas()
    {
        var objectId = Guid.CreateVersion7();
        var user = User.FirstSignIn(objectId, "Meera Nair", PeopleApi.UniqueWorkEmail(), isAdministrator: false, DateTimeOffset.UnixEpoch).Value;
        user.Deactivate(DeactivationReason.Administrator);
        await RegisterAsync(user);

        Assert.False(await AdmitAsync(new SignedInPerson(objectId, "Someone Else", PeopleApi.UniqueWorkEmail(), IsAdministrator: false)));

        var record = await RecordOfAsync(objectId);
        Assert.NotNull(record);
        Assert.Equal("Meera Nair", record.DisplayName);
        Assert.Equal(DateTimeOffset.UnixEpoch, record.LastSignedInAt);
    }

    [Fact]
    public async Task AdmitAsync_DeletedRecord_StartsANewRecord()
    {
        var objectId = Guid.CreateVersion7();
        var deleted = await RegisterAsync(User.FirstSignIn(objectId, "Meera Nair", PeopleApi.UniqueWorkEmail(), isAdministrator: false, DateTimeOffset.UnixEpoch).Value);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<UsersDbContext>();
            context.Users.Remove(await context.Users.SingleAsync(u => u.Id == deleted, TestContext.Current.CancellationToken));
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        Assert.True(await AdmitAsync(new SignedInPerson(objectId, "Meera Nair", PeopleApi.UniqueWorkEmail(), IsAdministrator: false)));

        var record = await RecordOfAsync(objectId);
        Assert.NotNull(record);
        Assert.NotEqual(deleted, record.Id);
    }

    [Fact]
    public async Task AdmitAsync_MoreFirstSignInsOfOnePersonAtOnceThanAttempts_AdmitsEveryOneOnOneRecord()
    {
        var person = new SignedInPerson(Guid.CreateVersion7(), "Meera Nair", PeopleApi.UniqueWorkEmail(), IsAdministrator: false);

        var admitted = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => AdmitAsync(person), TestContext.Current.CancellationToken)));

        Assert.All(admitted, Assert.True);
        await using var scope = factory.Services.CreateAsyncScope();
        Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<UsersDbContext>().Users.CountAsync(u => u.EntraObjectId == person.ObjectId, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AdmitAsync_ClaimsWithoutAnEmail_Throws()
    {
        var person = new SignedInPerson(Guid.CreateVersion7(), "Meera Nair", string.Empty, IsAdministrator: false);

        await Assert.ThrowsAsync<InvalidOperationException>(() => AdmitAsync(person));
        Assert.Null(await RecordOfAsync(person.ObjectId));
    }

    [Fact]
    public async Task AdmissionOfAsync_ActiveRecord_ReturnsTheRolesAssignedToIt()
    {
        var objectId = Guid.CreateVersion7();
        await RegisterAsync(User.Invite(objectId, "Meera Nair", PeopleApi.UniqueWorkEmail(), null, null, null, [ErpRole.Manager, ErpRole.Finance]).Value);

        var admission = await AdmissionOfAsync(objectId);

        Assert.NotNull(admission);
        Assert.Equal([ErpRole.Finance, ErpRole.Manager], admission.AssignedRoles.Order());
    }

    [Fact]
    public async Task AdmissionOfAsync_ActiveRecordWithoutAssignedRoles_ReturnsNoRoles()
    {
        var objectId = Guid.CreateVersion7();
        await RegisterAsync(User.FirstSignIn(objectId, "Meera Nair", PeopleApi.UniqueWorkEmail(), isAdministrator: false, DateTimeOffset.UnixEpoch).Value);

        var admission = await AdmissionOfAsync(objectId);

        Assert.NotNull(admission);
        Assert.Empty(admission.AssignedRoles);
    }

    [Fact]
    public async Task AdmissionOfAsync_RecordWhoseStoredRolesNameRolesTheErpDoesNotAssign_ReturnsOnlyTheAssignableOnes()
    {
        var objectId = Guid.CreateVersion7();
        var id = await RegisterAsync(User.FirstSignIn(objectId, "Meera Nair", PeopleApi.UniqueWorkEmail(), isAdministrator: false, DateTimeOffset.UnixEpoch).Value);
        await PeopleApi.StoreRolesAsync(factory, id.Value, "[\"Administrator\",\"Employee\",\"Hr\"]");

        var admission = await AdmissionOfAsync(objectId);

        Assert.NotNull(admission);
        Assert.Equal([ErpRole.Hr], admission.AssignedRoles);
    }

    [Fact]
    public async Task AdmissionOfAsync_DeactivatedRecord_ReturnsNull()
    {
        var objectId = Guid.CreateVersion7();
        var user = User.FirstSignIn(objectId, "Meera Nair", PeopleApi.UniqueWorkEmail(), isAdministrator: false, DateTimeOffset.UnixEpoch).Value;
        user.Deactivate(DeactivationReason.Administrator);
        await RegisterAsync(user);

        Assert.Null(await AdmissionOfAsync(objectId));
    }

    [Fact]
    public async Task AdmissionOfAsync_NoRecord_ReturnsNull()
    {
        Assert.Null(await AdmissionOfAsync(Guid.CreateVersion7()));
    }

    private async Task<bool> AdmitAsync(SignedInPerson person)
    {
        await using var scope = factory.Services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<IPersonAdmission>().AdmitAsync(person, TestContext.Current.CancellationToken);
    }

    private async Task<PersonAdmission?> AdmissionOfAsync(Guid objectId)
    {
        await using var scope = factory.Services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<IPersonAdmission>().AdmissionOfAsync(objectId, TestContext.Current.CancellationToken);
    }

    private async Task<UserId> RegisterAsync(User user)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<UsersDbContext>();
        context.Users.Add(user);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return user.Id;
    }

    private async Task<User?> RecordOfAsync(Guid objectId)
    {
        await using var scope = factory.Services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<UsersDbContext>().Users
            .AsNoTracking()
            .SingleOrDefaultAsync(u => u.EntraObjectId == objectId, TestContext.Current.CancellationToken);
    }
}

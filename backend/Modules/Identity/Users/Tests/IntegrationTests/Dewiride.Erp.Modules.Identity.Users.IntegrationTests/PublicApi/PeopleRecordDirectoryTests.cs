using Dewiride.Erp.BuildingBlocks.Kernel.Access;
using Dewiride.Erp.Modules.Identity.Users.Contracts.People;
using Dewiride.Erp.Modules.Identity.Users.IntegrationTests.People.Endpoints;
using Dewiride.Erp.Modules.Identity.Users.People.Domain;
using Dewiride.Erp.Modules.Identity.Users.Persistence;
using Dewiride.Erp.Testing;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Identity.Users.IntegrationTests.PublicApi;

public sealed class PeopleRecordDirectoryTests(ErpApiFactory factory) : IClassFixture<ErpApiFactory>
{
    [Fact]
    public async Task RecordsOfAsync_ActivePeople_AnswersTheirNamesWorkEmailsAndRoles()
    {
        var accountant = User.Register("Kavya Iyer", PeopleApi.UniqueWorkEmail(), null, null, null, [ErpRole.Finance, ErpRole.Manager]).Value;
        var administrator = User.FirstSignIn(Guid.CreateVersion7(), "Rohan Das", PeopleApi.UniqueWorkEmail(), isAdministrator: true, DateTimeOffset.UnixEpoch).Value;
        await SaveAsync(accountant, administrator, User.Register("Nisha Menon", PeopleApi.UniqueWorkEmail(), null, null, null, []).Value);

        var records = await RecordsOfAsync(accountant.Id.Value, administrator.Id.Value, accountant.Id.Value);

        Assert.Equal(2, records.Count);
        var first = records.Single(record => record.Id == accountant.Id.Value);
        Assert.Equal(("Kavya Iyer", accountant.WorkEmail, true), (first.DisplayName, first.WorkEmail, first.IsActive));
        Assert.Equal([ErpRole.Finance, ErpRole.Manager], first.Roles.Order());
        var second = records.Single(record => record.Id == administrator.Id.Value);
        Assert.Equal(("Rohan Das", administrator.WorkEmail, true), (second.DisplayName, second.WorkEmail, second.IsActive));
        Assert.Equal([ErpRole.Administrator], second.Roles);
    }

    [Fact]
    public async Task RecordsOfAsync_DeactivatedAndDeletedPeople_AnswersThemAsNotActiveAndLeavesOutAnUnknownId()
    {
        var deactivated = User.Register("Rohan Das", PeopleApi.UniqueWorkEmail(), null, null, null, []).Value;
        deactivated.Deactivate(DeactivationReason.Administrator);
        var deleted = User.Register("Nisha Menon", PeopleApi.UniqueWorkEmail(), null, null, null, []).Value;
        await SaveAsync(deactivated, deleted);
        await DeleteAsync(deleted);

        var records = await RecordsOfAsync(deactivated.Id.Value, deleted.Id.Value, Guid.CreateVersion7());

        Assert.Equal(["Nisha Menon", "Rohan Das"], records.Select(record => record.DisplayName).Order(StringComparer.Ordinal));
        Assert.All(records, record => Assert.False(record.IsActive));
    }

    [Fact]
    public async Task RecordsOfAsync_NobodyAskedFor_IsEmpty()
    {
        Assert.Empty(await RecordsOfAsync());
    }

    private async Task<IReadOnlyList<PersonRecord>> RecordsOfAsync(params Guid[] personIds)
    {
        await using var scope = factory.Services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<IPeopleRecords>().RecordsOfAsync(personIds, TestContext.Current.CancellationToken);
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

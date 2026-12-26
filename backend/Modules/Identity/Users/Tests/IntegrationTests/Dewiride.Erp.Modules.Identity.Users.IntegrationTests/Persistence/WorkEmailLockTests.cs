using System.Net;
using Dewiride.Erp.BuildingBlocks.Persistence.UnitOfWork;
using Dewiride.Erp.Modules.Identity.Users.IntegrationTests.People.Endpoints;
using Dewiride.Erp.Modules.Identity.Users.Persistence;

namespace Dewiride.Erp.Modules.Identity.Users.IntegrationTests.Persistence;

[Collection(LockHolders.Name)]
public sealed class WorkEmailLockTests(InvitationEndpointsTests.Fixture fixture) : IClassFixture<InvitationEndpointsTests.Fixture>
{
    [Fact]
    public async Task RegisterAndInvite_WhileAnotherPersonIsBeingAdded_Return409AndSaveNobody()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = await InvitationApi.SignedInAdministratorAsync(fixture.Factory);
        var invited = InvitationApi.DirectoryPerson("Meera Nair");
        InvitationApi.DirectoryOf(fixture.Factory).Add(invited);
        var registered = PeopleApi.Person(PeopleApi.UniqueWorkEmail());

        await using (var scope = fixture.Factory.Services.CreateAsyncScope())
        {
            var holder = scope.ServiceProvider.GetRequiredService<UsersDbContext>();
            await using var transaction = await holder.Database.BeginTransactionAsync(cancellationToken);
            Assert.True(await TransactionLocks.TryAcquireExclusiveAsync(holder, WorkEmailLock.Resource, WorkEmailLock.Timeout, cancellationToken));

            var refused = await Task.WhenAll(PeopleApi.PostAsync(client, registered), InvitationApi.PostAsync(client, InvitationApi.Invitation(invited.ObjectId)));

            foreach (var response in refused)
            {
                using (response)
                {
                    Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
                    Assert.Equal("concurrency.conflict", PeopleApi.CodeOf(await PeopleApi.ReadProblemAsync(response)));
                }
            }

            await transaction.RollbackAsync(cancellationToken);
        }

        using var registeredAgain = await PeopleApi.PostAsync(client, registered);
        using var invitedAgain = await InvitationApi.PostAsync(client, InvitationApi.Invitation(invited.ObjectId));
        Assert.Equal(HttpStatusCode.Created, registeredAgain.StatusCode);
        Assert.Equal(HttpStatusCode.Created, invitedAgain.StatusCode);
    }

    [Fact]
    public async Task RegisterAndInvite_OneWorkEmailAtTheSameMoment_SaveOnePersonAndTellTheOthersItIsTaken()
    {
        using var client = await InvitationApi.SignedInAdministratorAsync(fixture.Factory);
        var person = InvitationApi.DirectoryPerson("Meera Nair");
        InvitationApi.DirectoryOf(fixture.Factory).Add(person);

        var responses = await Task.WhenAll(
            PeopleApi.PostAsync(client, PeopleApi.Person(person.UserPrincipalName)),
            PeopleApi.PostAsync(client, PeopleApi.Person(person.UserPrincipalName)),
            InvitationApi.PostAsync(client, InvitationApi.Invitation(person.ObjectId)));

        var refusals = new List<string?>();
        foreach (var response in responses)
        {
            using (response)
            {
                if (response.StatusCode != HttpStatusCode.Created)
                {
                    Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
                    refusals.Add(PeopleApi.CodeOf(await PeopleApi.ReadProblemAsync(response)));
                }
            }
        }

        Assert.Equal(["user.work-email-taken", "user.work-email-taken"], refusals);
    }
}

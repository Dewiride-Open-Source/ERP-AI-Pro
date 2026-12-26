using System.Net;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Contacts.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Persistence;

public sealed class ContactEmailLockTests(ErpApiFactory factory) : IClassFixture<ErpApiFactory>
{
    [Fact]
    public async Task Saves_WhileAnotherSaveHoldsTheLockOfTheClient_Return409AndSaveOnlyWhatNeedsNoLock()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = factory.CreateClient().AsUser(TestUsers.Administrator);
        var clientId = await ContactsApi.ClientAsync(client);
        var otherClientId = await ContactsApi.ClientAsync(client);
        var added = new ContactBody();

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var holder = scope.ServiceProvider.GetRequiredService<CoreDbContext>();
            await using var transaction = await holder.Database.BeginTransactionAsync(cancellationToken);
            Assert.True(await ContactEmailLock.TryAcquireAsync(holder, ClientId.From(clientId), cancellationToken));

            using var refused = await ContactsApi.PostAsync(client, clientId, added);
            using var withoutAnEmail = await ContactsApi.PostAsync(client, clientId, added with { WorkEmail = null });
            using var atAnotherClient = await ContactsApi.PostAsync(client, otherClientId, added);

            await ClientsApi.AssertProblemAsync(refused, HttpStatusCode.Conflict, "concurrency.conflict");
            Assert.Equal((HttpStatusCode.Created, HttpStatusCode.Created), (withoutAnEmail.StatusCode, atAnotherClient.StatusCode));
            await transaction.RollbackAsync(cancellationToken);
        }

        using var again = await ContactsApi.PostAsync(client, clientId, added);
        Assert.Equal(HttpStatusCode.Created, again.StatusCode);
    }
}

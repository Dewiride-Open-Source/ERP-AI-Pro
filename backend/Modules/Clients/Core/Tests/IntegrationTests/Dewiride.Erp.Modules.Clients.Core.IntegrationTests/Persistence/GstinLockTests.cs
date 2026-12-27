using System.Net;
using Dewiride.Erp.BuildingBlocks.Persistence.UnitOfWork;
using Dewiride.Erp.Modules.Clients.Core.Clients.Endpoints.Responses;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Persistence;

[Collection(GstinLockHolders.Name)]
public sealed class GstinLockTests(ErpApiFactory factory) : IClassFixture<ErpApiFactory>
{
    [Fact]
    public async Task Saves_WhileAnotherSaveHoldsTheGstinLock_Return409AndSaveOnlyTheClientWithoutAGstin()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = factory.CreateClient().AsUser(TestUsers.Administrator);
        var added = ClientBody.Registered();
        var kept = ClientBody.Registered();
        var existing = await ClientsApi.CreateAsync(client, kept);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var holder = scope.ServiceProvider.GetRequiredService<CoreDbContext>();
            await using var transaction = await holder.Database.BeginTransactionAsync(cancellationToken);
            Assert.True(await TransactionLocks.TryAcquireExclusiveAsync(holder, GstinLock.Resource, GstinLock.Timeout, cancellationToken));

            var refused = await Task.WhenAll(
                ClientsApi.PostAsync(client, added),
                ClientsApi.ImportAsync(client, added),
                ClientsApi.ChangeAsync(client, existing.Id, kept with { PaymentDays = 45 }, existing.Version));
            using var withoutAGstin = await ClientsApi.PostAsync(client, ClientBody.Unregistered());

            foreach (var response in refused)
            {
                using (response)
                {
                    await ClientsApi.AssertProblemAsync(response, HttpStatusCode.Conflict, "concurrency.conflict");
                }
            }

            Assert.Equal(HttpStatusCode.Created, withoutAGstin.StatusCode);
            await transaction.RollbackAsync(cancellationToken);
        }

        using var current = await ClientsApi.GetAsync(client, existing.Id);
        Assert.Equal(existing, await ClientsApi.ReadAsync<ClientResponse>(current));
        using var again = await ClientsApi.PostAsync(client, added);
        Assert.Equal(HttpStatusCode.Created, again.StatusCode);
    }
}

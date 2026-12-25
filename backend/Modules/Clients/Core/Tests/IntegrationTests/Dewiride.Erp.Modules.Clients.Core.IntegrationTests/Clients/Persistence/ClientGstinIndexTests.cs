using Dewiride.Erp.BuildingBlocks.Kernel.Taxation;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Dewiride.Erp.Testing;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Persistence;

public sealed class ClientGstinIndexTests(ErpApiFactory factory) : IClassFixture<ErpApiFactory>
{
    // A save through the API finds the other client under a lock first; the index refuses the second one whatever writes it.
    [Fact]
    public async Task Save_TwoClientsOfOneGstin_IsRefusedByTheDatabase()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<CoreDbContext>();
        var gstin = "27" + Guid.CreateVersion7().ToString("N")[^(Gstins.Length - Gstins.StateCodeLength)..];
        context.Clients.AddRange(Client.Create(Registered(gstin)), Client.Create(Registered(gstin)));

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync(TestContext.Current.CancellationToken));
    }

    private static ClientProfile Registered(string gstin)
    {
        var entry = new ClientEntry(
            RecipientKind.Registered,
            gstin,
            "Sahyadri Foods Private Limited",
            TradeName: null,
            "12 Station Road",
            AddressLine2: null,
            "Pune",
            StateCode: null,
            "411001",
            CountryCode: null,
            InvoiceEmail: null,
            PhoneNumber: null,
            Currency: null,
            PaymentDays: 30,
            Tan: null);

        return ClientProfile.From(entry).Value;
    }
}

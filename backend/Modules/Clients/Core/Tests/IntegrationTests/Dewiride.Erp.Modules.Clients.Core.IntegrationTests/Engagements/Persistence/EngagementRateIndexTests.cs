using Dewiride.Erp.BuildingBlocks.Kernel.Monetary;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Rates;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Contacts.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Engagements.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Shared;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Engagements.Persistence;

public sealed class EngagementRateIndexTests(ErpApiFactory factory) : IClassFixture<ErpApiFactory>
{
    // The terms refuse two rates of one designation from one day; the index refuses the second one whatever writes it.
    [Fact]
    public async Task Save_TwoRatesOfOneDesignationFromOneDay_IsRefusedByTheDatabase()
    {
        using var administrator = factory.CreateClient().AsUser(TestUsers.Administrator);
        var person = await CompanyApi.RegisterPersonAsync(administrator, "Anita Rao", CompanyApi.UniqueWorkEmail());
        var engagement = await EngagementsApi.CreateAsync(administrator, await ContactsApi.ClientAsync(administrator), EngagementBody.FixedPrice(person.Id));
        var rate = new AgreedRate(Guid.CreateVersion7(), RateUnit.Hour, new Money(2_500m, Currency.Inr), EngagementBody.FirstDay);
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<CoreDbContext>();
        context.EngagementRates.Add(EngagementRate.Agree(EngagementId.From(engagement.Id), rate));
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        context.EngagementRates.Add(EngagementRate.Agree(EngagementId.From(engagement.Id), rate with { Unit = RateUnit.Day }));

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync(TestContext.Current.CancellationToken));
    }
}

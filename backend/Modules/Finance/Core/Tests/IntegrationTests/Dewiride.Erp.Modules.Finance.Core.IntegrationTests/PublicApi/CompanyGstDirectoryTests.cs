using Dewiride.Erp.Modules.Finance.Core.Contracts.GstRegistrations;
using Dewiride.Erp.Modules.Finance.Core.IntegrationTests.GstRegistrations.Endpoints;
using Dewiride.Erp.Modules.Finance.Core.IntegrationTests.Shared;

namespace Dewiride.Erp.Modules.Finance.Core.IntegrationTests.PublicApi;

[Collection(CompanyRegistration.Name)]
public sealed class CompanyGstDirectoryTests(FinanceHost host) : IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await host.ClearRegistrationAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Find_BeforeTheCompanysNumberIsEntered_IsNull()
    {
        Assert.Null(await FindAsync(new DateOnly(2026, 12, 27)));
    }

    [Theory]
    [InlineData(2026, 3, 31, null)]
    [InlineData(2026, 4, 1, "AD270326000000A")]
    [InlineData(2027, 3, 31, "AD270326000000A")]
    [InlineData(2027, 4, 1, null)]
    public async Task Find_OnADate_AnswersTheLetterOfItsFinancialYearOnly(int year, int month, int day, string? letter)
    {
        using var client = host.Administrator();
        await GstRegistrationApi.EnteredAsync(client, "27AAAAA0000A1Z5");
        await GstRegistrationApi.EnteredLetterAsync(client, "2026-27", "AD270326000000A");

        Assert.Equal(new CompanyGst("27AAAAA0000A1Z5", "27", letter), await FindAsync(new DateOnly(year, month, day)));
    }

    private async Task<CompanyGst?> FindAsync(DateOnly on)
    {
        await using var scope = host.Factory.Services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<ICompanyGst>().FindAsync(on, TestContext.Current.CancellationToken);
    }
}

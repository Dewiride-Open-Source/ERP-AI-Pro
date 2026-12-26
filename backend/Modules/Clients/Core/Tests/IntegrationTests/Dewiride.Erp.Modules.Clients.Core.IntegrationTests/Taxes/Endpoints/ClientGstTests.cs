using Dewiride.Erp.BuildingBlocks.Kernel.Time;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Shared;
using Dewiride.Erp.Modules.Clients.Core.Taxes.Endpoints.Responses;
using Dewiride.Erp.Testing.Finance;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Taxes.Endpoints;

// A client in India is in Maharashtra, State code 27, unless its test names another State or Union Territory.
[Collection(CompanyRegistration.Name)]
public sealed class ClientGstTests(ClientsHost host) : IAsyncLifetime
{
    private const string Letter = "AD270326000000A";

    public async ValueTask InitializeAsync() => await CompanyGstResets.ResetAsync(host.Factory.Services, TestContext.Current.CancellationToken);

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Theory]
    [InlineData("registered")]
    [InlineData("overseas")]
    public async Task Get_BeforeTheCompanysGstNumberIsEntered_HasNoGst(string kind)
    {
        using var client = host.Administrator();
        var created = await ClientsApi.CreateAsync(client, ClientBody.Of(kind));

        var taxes = await TaxesApi.ReadAsync(client, created.Id);

        Assert.Equal(IndianStandardTime.Today(TimeProvider.System), taxes.On);
        Assert.Null(taxes.Gst);
        Assert.Null(taxes.Deduction);
    }

    [Theory]
    [InlineData("registered", "27AAACA0000A1Z5", "Maharashtra", GstTreatment.CentralAndStateTax)]
    [InlineData("unregistered", "27AAACA0000A1Z5", "Maharashtra", GstTreatment.CentralAndStateTax)]
    [InlineData("registered", "08AAACA0000A1Z5", "Rajasthan", GstTreatment.IntegratedTax)]
    [InlineData("unregistered", "08AAACA0000A1Z5", "Rajasthan", GstTreatment.IntegratedTax)]
    public async Task Get_ClientInIndia_CarriesTheGstOfTheTwoStates(string kind, string gstin, string companyState, GstTreatment expected)
    {
        using var client = host.Administrator();
        await CompanyGstApi.EnterNumberAsync(client, gstin);
        var created = await ClientsApi.CreateAsync(client, ClientBody.Of(kind));

        var taxes = await TaxesApi.ReadAsync(client, created.Id, "2026-12-27");

        Assert.Equal(
            new ClientGstResponse(expected, gstin[..2], companyState, "2026-27", LetterOfUndertaking: null, LetterOfUndertakingMissing: false),
            taxes.Gst);
    }

    [Theory]
    [InlineData("04", "Chandigarh")]
    [InlineData("97", "Other Territory")]
    public async Task Get_CompanyAndClientInOneUnionTerritoryWithoutALegislature_CarriesUnionTerritoryTax(string stateCode, string stateName)
    {
        using var client = host.Administrator();
        await CompanyGstApi.EnterNumberAsync(client, stateCode + "AAACA0000A1Z5");
        var created = await ClientsApi.CreateAsync(client, ClientBody.Registered(stateCode));

        var gst = (await TaxesApi.ReadAsync(client, created.Id)).Gst;

        Assert.Equal((GstTreatment.CentralAndUnionTerritoryTax, stateName), (gst?.Treatment, gst?.CompanyStateName));
    }

    [Fact]
    public async Task Get_CompanyAndClientInOneUnionTerritoryWithALegislature_CarriesStateTax()
    {
        using var client = host.Administrator();
        await CompanyGstApi.EnterNumberAsync(client, "07AAACA0000A1Z5");
        var created = await ClientsApi.CreateAsync(client, ClientBody.Registered("07"));

        var gst = (await TaxesApi.ReadAsync(client, created.Id)).Gst;

        Assert.Equal((GstTreatment.CentralAndStateTax, "Delhi"), (gst?.Treatment, gst?.CompanyStateName));
    }

    [Theory]
    [InlineData("specialEconomicZone")]
    [InlineData("overseas")]
    public async Task Get_ClientInASpecialEconomicZoneOrOutsideIndia_GoesWithoutGstOnlyInAYearWithALetter(string kind)
    {
        using var client = host.Administrator();
        await CompanyGstApi.EnterNumberAsync(client, "27AAACA0000A1Z5");
        await CompanyGstApi.EnterLetterAsync(client, "2026-27", Letter);
        var created = await ClientsApi.CreateAsync(client, ClientBody.Of(kind));

        var lastDayBefore = await TaxesApi.ReadAsync(client, created.Id, "2026-03-31");
        var firstDay = await TaxesApi.ReadAsync(client, created.Id, "2026-04-01");
        var lastDay = await TaxesApi.ReadAsync(client, created.Id, "2027-03-31");
        var dayAfter = await TaxesApi.ReadAsync(client, created.Id, "2027-04-01");

        Assert.Equal(new ClientGstResponse(GstTreatment.IntegratedTax, "27", "Maharashtra", "2025-26", null, LetterOfUndertakingMissing: true), lastDayBefore.Gst);
        Assert.Equal(new ClientGstResponse(GstTreatment.ZeroRated, "27", "Maharashtra", "2026-27", Letter, LetterOfUndertakingMissing: false), firstDay.Gst);
        Assert.Equal(firstDay.Gst, lastDay.Gst);
        Assert.Equal(new ClientGstResponse(GstTreatment.IntegratedTax, "27", "Maharashtra", "2027-28", null, LetterOfUndertakingMissing: true), dayAfter.Gst);
    }

    [Fact]
    public async Task Find_ThroughTheContract_AnswersWhatThePageShows()
    {
        using var client = host.Administrator();
        await CompanyGstApi.EnterNumberAsync(client, "08AAACA0000A1Z5");
        var created = await ClientsApi.CreateAsync(client, ClientBody.Registered());
        using var chosen = await ClientsApi.ChangeTaxDeductionAsync(client, created.Id, "technicalServices", created.Version);
        await using var scope = host.Factory.Services.CreateAsyncScope();
        var directory = scope.ServiceProvider.GetRequiredService<IClientTaxes>();

        var found = await directory.FindAsync(created.Id, new DateOnly(2026, 12, 27), TestContext.Current.CancellationToken);
        var none = await directory.FindAsync(Guid.CreateVersion7(), new DateOnly(2026, 12, 27), TestContext.Current.CancellationToken);

        Assert.Equal(new ClientGst(GstTreatment.IntegratedTax, "08", new FinancialYear(2026), LetterOfUndertaking: null, LetterOfUndertakingMissing: false), found?.Gst);
        Assert.Equal((ClientTaxDeduction.TechnicalServices, 2m), (found?.Deduction?.Deduction, found?.Deduction?.Rate?.Value));
        Assert.Null(none);
    }
}

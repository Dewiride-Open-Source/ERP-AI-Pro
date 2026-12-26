using System.Net;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.Modules.Clients.Core.Clients.Endpoints.Responses;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Shared;
using Dewiride.Erp.Modules.Clients.Core.Taxes.Endpoints.Responses;
using Dewiride.Erp.Testing.Finance;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Taxes.Endpoints;

// The rates and limits are those of section 393(1) of the Income-tax Act, 2025, as the ERP keeps them from 1 April 2026.
[Collection(CompanyRegistration.Name)]
public sealed class TaxDeductionTests(ClientsHost host) : IAsyncLifetime
{
    private const string ServicesProvision = "Income-tax Act, 2025, section 393(1) [Table: Sl. No. 6(iii)]";

    private const string ContractorsProvision = "Income-tax Act, 2025, section 393(1) [Table: Sl. No. 6(i)]";

    private static readonly TaxDeductionLimitResponse[] ServiceLimits = [new(TaxDeductionLimitMeasure.PaymentsOfTheYear, 50_000m)];

    private static readonly TaxDeductionLimitResponse[] ContractorLimits =
    [
        new(TaxDeductionLimitMeasure.SinglePayment, 30_000m),
        new(TaxDeductionLimitMeasure.PaymentsOfTheYear, 100_000m),
    ];

    public async ValueTask InitializeAsync() => await CompanyGstResets.ResetAsync(host.Factory.Services, TestContext.Current.CancellationToken);

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Theory]
    [InlineData("27AAACA0000A1Z5", 2)]
    [InlineData("27AAAPA0000A1Z5", 1)]
    [InlineData(null, 2)]
    public async Task List_OnADateWithRates_NamesTheRateProvisionAndLimitsForWhatTheCompanyIs(string? gstin, int contractRate)
    {
        using var client = host.Administrator();
        if (gstin is not null)
        {
            await CompanyGstApi.EnterNumberAsync(client, gstin);
        }

        var listed = await TaxesApi.ReadDeductionsAsync(client, "2026-12-27");

        Assert.Equivalent(
            new TaxDeductionsResponse(
                new DateOnly(2026, 12, 27),
                [
                    new(ClientTaxDeduction.TechnicalServices, 2m, ServicesProvision, ServiceLimits),
                    new(ClientTaxDeduction.ProfessionalServices, 10m, ServicesProvision, ServiceLimits),
                    new(ClientTaxDeduction.ContractWork, contractRate, ContractorsProvision, ContractorLimits),
                ]),
            listed,
            strict: true);
    }

    [Fact]
    public async Task List_OnADateBeforeTheRatesTheErpHolds_NamesEveryDeductionWithoutARate()
    {
        using var client = host.Administrator();

        var listed = await TaxesApi.ReadDeductionsAsync(client, "2026-03-31");

        Assert.Equal([ClientTaxDeduction.TechnicalServices, ClientTaxDeduction.ProfessionalServices, ClientTaxDeduction.ContractWork], listed.Deductions.Select(deduction => deduction.TaxDeduction));
        Assert.All(listed.Deductions, deduction => Assert.Equal((null, null, 0), (deduction.Rate, deduction.Provision, deduction.Limits.Count)));
    }

    [Theory]
    [InlineData("technicalServices", ClientTaxDeduction.TechnicalServices, 2, ServicesProvision)]
    [InlineData("professionalServices", ClientTaxDeduction.ProfessionalServices, 10, ServicesProvision)]
    [InlineData("contractWork", ClientTaxDeduction.ContractWork, 2, ContractorsProvision)]
    public async Task Change_ToADeduction_ShowsItsTermsOnTheClientsTaxes(string chosen, ClientTaxDeduction deduction, int rate, string provision)
    {
        using var client = host.Administrator();
        var created = await ClientsApi.CreateAsync(client, ClientBody.Registered());

        using var response = await ClientsApi.ChangeTaxDeductionAsync(client, created.Id, chosen, created.Version);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var changed = await ClientsApi.ReadAsync<ClientResponse>(response);
        Assert.Equal(created with { TaxDeduction = deduction, Version = changed.Version }, changed);
        var terms = (await TaxesApi.ReadAsync(client, created.Id, "2026-12-27")).Deduction;
        Assert.Equal((deduction, (decimal?)rate, provision), (terms?.TaxDeduction, terms?.Rate, terms?.Provision));
        Assert.Equal(deduction == ClientTaxDeduction.ContractWork ? ContractorLimits : ServiceLimits, terms?.Limits);
    }

    [Theory]
    [InlineData("27AAAPA0000A1Z5")]
    [InlineData("27AAAHA0000A1Z5")]
    public async Task Get_ForACompanyThatIsAPersonOrAFamily_HasTheirRateForWorkUnderAContract(string gstin)
    {
        using var client = host.Administrator();
        await CompanyGstApi.EnterNumberAsync(client, gstin);
        var created = await ClientsApi.CreateAsync(client, ClientBody.Registered());
        using var chosen = await ClientsApi.ChangeTaxDeductionAsync(client, created.Id, "contractWork", created.Version);

        var terms = (await TaxesApi.ReadAsync(client, created.Id, "2026-12-27")).Deduction;

        Assert.Equal((ClientTaxDeduction.ContractWork, 1m, ContractorsProvision), (terms?.TaxDeduction, terms?.Rate, terms?.Provision));
    }

    [Fact]
    public async Task Change_ToNothing_IsKeptAsAChoiceWithoutARate()
    {
        using var client = host.Administrator();
        var created = await ClientsApi.CreateAsync(client, ClientBody.Unregistered());

        using var response = await ClientsApi.ChangeTaxDeductionAsync(client, created.Id, "nothing", created.Version);

        Assert.Equal(ClientTaxDeduction.Nothing, (await ClientsApi.ReadAsync<ClientResponse>(response)).TaxDeduction);
        var terms = (await TaxesApi.ReadAsync(client, created.Id)).Deduction;
        Assert.Equal((ClientTaxDeduction.Nothing, null, null, 0), (terms?.TaxDeduction, terms?.Rate, terms?.Provision, terms?.Limits.Count));
    }

    [Fact]
    public async Task Change_OfTheDetails_KeepsTheDeductionAndTheHistoryNamesOnlyWhatChanged()
    {
        using var client = host.Administrator();
        var body = ClientBody.Registered();
        var created = await ClientsApi.CreateAsync(client, body);
        using var chosen = await ClientsApi.ChangeTaxDeductionAsync(client, created.Id, "professionalServices", created.Version);
        var version = (await ClientsApi.ReadAsync<ClientResponse>(chosen)).Version;

        using var response = await ClientsApi.ChangeAsync(client, created.Id, body with { PaymentDays = 45 }, version);

        var changed = await ClientsApi.ReadAsync<ClientResponse>(response);
        Assert.Equal((ClientTaxDeduction.ProfessionalServices, 45), (changed.TaxDeduction, changed.PaymentDays));
        var history = await ClientsApi.ChangesOfAsync(client, created.Id);
        Assert.Equal(new RecordedValue("taxDeduction", ChangeValueKind.Enum, null, "professionalServices"), Assert.Single(history[1].Changes));
        Assert.Equal("paymentDays", Assert.Single(history[2].Changes).Property);
    }

    [Fact]
    public async Task Change_OfAClientOutsideIndia_Returns400KeyedByTheDeduction()
    {
        using var client = host.Administrator();
        var created = await ClientsApi.CreateAsync(client, ClientBody.Overseas());

        using var response = await ClientsApi.ChangeTaxDeductionAsync(client, created.Id, "technicalServices", created.Version);

        await ClientsApi.AssertInvalidAsync(response, "client.tax-deduction-not-of-kind", "taxDeduction");
        Assert.Null((await TaxesApi.ReadAsync(client, created.Id)).Deduction);
    }

    [Fact]
    public async Task Change_ToAClientOutsideIndia_ForgetsTheDeduction()
    {
        using var client = host.Administrator();
        var created = await ClientsApi.CreateAsync(client, ClientBody.Registered());
        using var chosen = await ClientsApi.ChangeTaxDeductionAsync(client, created.Id, "contractWork", created.Version);
        var version = (await ClientsApi.ReadAsync<ClientResponse>(chosen)).Version;

        using var response = await ClientsApi.ChangeAsync(client, created.Id, ClientBody.Overseas(), version);

        Assert.Null((await ClientsApi.ReadAsync<ClientResponse>(response)).TaxDeduction);
    }

    [Fact]
    public async Task Change_FromAVersionThatChangedSince_Returns409AndKeepsTheLaterChoice()
    {
        using var client = host.Administrator();
        var created = await ClientsApi.CreateAsync(client, ClientBody.Registered());
        using var first = await ClientsApi.ChangeTaxDeductionAsync(client, created.Id, "contractWork", created.Version);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        using var stale = await ClientsApi.ChangeTaxDeductionAsync(client, created.Id, "nothing", created.Version);

        await ClientsApi.AssertProblemAsync(stale, HttpStatusCode.Conflict, "concurrency.conflict");
        Assert.Equal(ClientTaxDeduction.ContractWork, (await TaxesApi.ReadAsync(client, created.Id)).Deduction?.TaxDeduction);
    }

    [Fact]
    public async Task Change_WithoutADeduction_Returns400KeyedByIt()
    {
        using var client = host.Administrator();
        var created = await ClientsApi.CreateAsync(client, ClientBody.Registered());

        using var response = await client.PutAsJsonAsync(ClientsApi.Path($"/{created.Id}/tax-deduction"), new { version = created.Version }, ClientsApi.Json, TestContext.Current.CancellationToken);

        await ClientsApi.AssertInvalidAsync(response, "request.invalid", "taxDeduction");
    }

    [Fact]
    public async Task GetOrList_OnADateThatCannotBeRead_Returns400()
    {
        using var client = host.Administrator();
        var created = await ClientsApi.CreateAsync(client, ClientBody.Registered());

        using var taxes = await TaxesApi.GetAsync(client, created.Id, "31-03-2027");
        using var deductions = await TaxesApi.GetDeductionsAsync(client, "31-03-2027");

        await ClientsApi.AssertProblemAsync(taxes, HttpStatusCode.BadRequest, "request.malformed");
        await ClientsApi.AssertProblemAsync(deductions, HttpStatusCode.BadRequest, "request.malformed");
    }

    [Theory]
    [InlineData("0001-03-31")]
    [InlineData("9999-04-01")]
    public async Task GetOrList_OnADateOutsideEveryFinancialYear_Returns400KeyedByTheDate(string on)
    {
        using var client = host.Administrator();
        await CompanyGstApi.EnterNumberAsync(client, "27AAACA0000A1Z5");
        var created = await ClientsApi.CreateAsync(client, ClientBody.Registered());

        using var taxes = await TaxesApi.GetAsync(client, created.Id, on);
        using var deductions = await TaxesApi.GetDeductionsAsync(client, on);

        await ClientsApi.AssertInvalidAsync(taxes, "request.invalid", "on");
        await ClientsApi.AssertInvalidAsync(deductions, "request.invalid", "on");
    }

    [Theory]
    [InlineData("0001-04-01", null)]
    [InlineData("9999-03-31", "9998-99")]
    public async Task GetOrList_OnTheFirstAndTheLastDateTheyTake_AnswersWithTheGstOfAStateInForce(string on, string? financialYear)
    {
        using var client = host.Administrator();
        await CompanyGstApi.EnterNumberAsync(client, "27AAACA0000A1Z5");
        var created = await ClientsApi.CreateAsync(client, ClientBody.Registered());

        var taxes = await TaxesApi.ReadAsync(client, created.Id, on);
        var deductions = await TaxesApi.ReadDeductionsAsync(client, on);

        Assert.Equal(financialYear, taxes.Gst?.FinancialYear);
        Assert.Equal(3, deductions.Deductions.Count);
    }

    [Fact]
    public async Task ChangeOrGet_ClientThatIsNone_Returns404()
    {
        using var client = host.Administrator();
        var version = (await ClientsApi.CreateAsync(client, ClientBody.Registered())).Version;
        var none = Guid.CreateVersion7();

        using var changed = await ClientsApi.ChangeTaxDeductionAsync(client, none, "nothing", version);
        using var read = await TaxesApi.GetAsync(client, none);

        await ClientsApi.AssertProblemAsync(changed, HttpStatusCode.NotFound, "client.not-found");
        await ClientsApi.AssertProblemAsync(read, HttpStatusCode.NotFound, "client.not-found");
    }
}

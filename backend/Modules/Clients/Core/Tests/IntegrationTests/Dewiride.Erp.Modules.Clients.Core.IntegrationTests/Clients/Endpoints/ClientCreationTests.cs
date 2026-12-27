using System.Net;
using Dewiride.Erp.Modules.Clients.Core.Clients.Endpoints.Responses;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Clients;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;
using Microsoft.Extensions.Logging.Testing;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;

public sealed class ClientCreationTests(ErpApiFactory factory) : IClassFixture<ErpApiFactory>
{
    [Fact]
    public async Task Create_RegisteredBusiness_KeepsItsNumbersTidiedAndTakesTheStateOfItsGstin()
    {
        using var client = Administrator();
        var gstin = ClientBody.UniqueGstin("27");
        var body = ClientBody.Registered() with
        {
            Gstin = $" {gstin.ToLowerInvariant()} ",
            LegalName = "  Sahyadri   Foods\tPrivate Limited ",
            TradeName = "Sahyadri",
            AddressLine2 = "Near the bus stand",
            PostalCode = "411 001",
            InvoiceEmail = "accounts@example.com",
            PhoneNumber = "98765 43210",
            PaymentDays = 45,
            Tan = "pnea12345b",
        };

        using var response = await ClientsApi.PostAsync(client, body);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await ClientsApi.ReadAsync<ClientResponse>(response);
        Assert.Equal(ClientsApi.Path($"/{created.Id}"), response.Headers.Location);
        Assert.Equal(7, created.Id.Version);
        var expected = new ClientResponse(
            created.Id,
            ClientKind.Registered,
            gstin,
            "Sahyadri Foods Private Limited",
            "Sahyadri",
            "12 Station Road",
            "Near the bus stand",
            "Pune",
            "27",
            "Maharashtra",
            "411001",
            "IN",
            "India",
            "accounts@example.com",
            "+919876543210",
            "INR",
            45,
            "PNEA12345B",
            TaxDeduction: null,
            ClientStatus.Active,
            created.Version);
        Assert.Equal(expected, created);
    }

    [Fact]
    public async Task Create_ClientOutsideIndia_KeepsItsCountryAndCurrencyAndHasNoState()
    {
        using var client = Administrator();
        var body = ClientBody.Overseas() with { City = "London", PostalCode = "sw1a 1aa", CountryCode = "gb", Currency = "gbp" };

        var created = await ClientsApi.CreateAsync(client, body);

        Assert.Equal(ClientKind.Overseas, created.Kind);
        Assert.Equal((null, null, null), (created.Gstin, created.StateCode, created.StateName));
        Assert.Equal(("SW1A 1AA", "GB", "GBP"), (created.PostalCode, created.CountryCode, created.Currency));
        Assert.Equal("United Kingdom of Great Britain and Northern Ireland", created.CountryName);
    }

    [Theory]
    [InlineData("unregistered", ClientKind.Unregistered)]
    [InlineData("specialEconomicZone", ClientKind.SpecialEconomicZone)]
    public async Task Create_OtherClientInIndia_IsInvoicedInRupees(string kind, ClientKind expected)
    {
        using var client = Administrator();

        var created = await ClientsApi.CreateAsync(client, ClientBody.Of(kind));

        Assert.Equal((expected, "27", "Maharashtra"), (created.Kind, created.StateCode, created.StateName));
        Assert.Equal(("IN", "INR", 30), (created.CountryCode, created.Currency, created.PaymentDays));
    }

    [Fact]
    public async Task Create_WithTheTaxItHoldsBack_KeepsItForAClientInIndiaAndRefusesItForOneOutside()
    {
        using var client = Administrator();

        var created = await ClientsApi.CreateAsync(client, ClientBody.Registered() with { TaxDeduction = "professionalServices" });
        using var refused = await ClientsApi.PostAsync(client, ClientBody.Overseas() with { TaxDeduction = "professionalServices" });

        Assert.Equal(ClientTaxDeduction.ProfessionalServices, created.TaxDeduction);
        await ClientsApi.AssertInvalidAsync(refused, "client.tax-deduction-not-of-kind", "taxDeduction");
    }

    [Fact]
    public async Task Create_StateCodeThatStoodForAnotherTerritoryBefore_NamesTheOneItStandsForToday()
    {
        using var client = Administrator();

        var created = await ClientsApi.CreateAsync(client, ClientBody.Registered("26"));

        Assert.Equal(("26", "Dadra and Nagar Haveli and Daman and Diu"), (created.StateCode, created.StateName));
    }

    [Theory]
    [InlineData("28")]
    [InlineData("25")]
    public async Task Create_GstinOfNoStateToday_Returns400KeyedByGstin(string stateCode)
    {
        using var client = Administrator();

        using var response = await ClientsApi.PostAsync(client, ClientBody.Registered(stateCode));

        await ClientsApi.AssertInvalidAsync(response, "client.gstin-state-unknown", "gstin");
    }

    [Fact]
    public async Task Create_StateThatIsNoneToday_Returns400KeyedByStateCode()
    {
        using var client = Administrator();

        using var response = await ClientsApi.PostAsync(client, ClientBody.Unregistered() with { StateCode = "25" });

        await ClientsApi.AssertInvalidAsync(response, "client.state-unknown", "stateCode");
    }

    [Fact]
    public async Task Create_CountryOnNoList_Returns400KeyedByCountryCode()
    {
        using var client = Administrator();

        using var response = await ClientsApi.PostAsync(client, ClientBody.Overseas() with { CountryCode = "ZZ" });

        await ClientsApi.AssertInvalidAsync(response, "client.country-unknown", "countryCode");
    }

    [Fact]
    public async Task Create_GstinOfAnotherClient_Returns409NamingThatClient()
    {
        using var client = Administrator();
        var body = ClientBody.Registered();
        var holder = await ClientsApi.CreateAsync(client, body);

        using var response = await ClientsApi.PostAsync(client, body with { LegalName = ClientBody.UniqueName("Client") });

        var problem = await ClientsApi.AssertProblemAsync(response, HttpStatusCode.Conflict, "client.gstin-taken");
        Assert.Contains(holder.LegalName, problem.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Create_OneGstinTwiceAtTheSameMoment_AddsOneClientAndLogsNothingOfTheGstin()
    {
        await using var logged = factory.WithWebHostBuilder(builder => builder.ConfigureServices(services => services.AddFakeLogging()));
        using var client = logged.CreateClient().AsUser(TestUsers.Administrator);
        var body = ClientBody.Registered();

        var answers = await Task.WhenAll(
            ClientsApi.PostAsync(client, body),
            ClientsApi.PostAsync(client, body with { LegalName = ClientBody.UniqueName("Client") }));

        using var added = Assert.Single(answers, answer => answer.StatusCode == HttpStatusCode.Created);
        using var refused = Assert.Single(answers, answer => answer.StatusCode != HttpStatusCode.Created);
        var created = await ClientsApi.ReadAsync<ClientResponse>(added);
        var problem = await ClientsApi.AssertProblemAsync(refused, HttpStatusCode.Conflict, "client.gstin-taken");
        Assert.Contains(created.LegalName, problem.Detail, StringComparison.Ordinal);
        Assert.DoesNotContain(
            logged.Services.GetRequiredService<FakeLogCollector>().GetSnapshot(),
            record => $"{record.Message} {record.Exception}".Contains(body.Gstin!, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Create_WithoutAKind_Returns400KeyedByKind()
    {
        using var client = Administrator();
        var body = ClientsApi.JsonOf(ClientBody.Registered());
        body.Remove("kind");

        using var response = await ClientsApi.PostAsync(client, body);

        await ClientsApi.AssertInvalidAsync(response, "request.invalid", "kind");
    }

    [Theory]
    [InlineData("legalName")]
    [InlineData("addressLine1")]
    [InlineData("city")]
    [InlineData("paymentDays")]
    public async Task Create_WithoutAFieldEveryClientHas_Returns400KeyedByIt(string member)
    {
        using var client = Administrator();
        var body = ClientBody.Registered();

        using var response = await ClientsApi.PostAsync(client, member switch
        {
            "legalName" => body with { LegalName = " " },
            "addressLine1" => body with { AddressLine1 = null },
            "city" => body with { City = null },
            _ => body with { PaymentDays = null },
        });

        await ClientsApi.AssertInvalidAsync(response, "request.invalid", member);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(366)]
    public async Task Create_PaymentDaysOutOfRange_Returns400KeyedByPaymentDays(int paymentDays)
    {
        using var client = Administrator();

        using var response = await ClientsApi.PostAsync(client, ClientBody.Registered() with { PaymentDays = paymentDays });

        await ClientsApi.AssertInvalidAsync(response, "request.invalid", "paymentDays");
    }

    [Fact]
    public async Task Create_KindThatIsNone_Returns400()
    {
        using var client = Administrator();

        using var response = await ClientsApi.PostAsync(client, ClientBody.Registered() with { Kind = "deemedExport" });

        await ClientsApi.AssertProblemAsync(response, HttpStatusCode.BadRequest, "request.malformed");
    }

    [Fact]
    public async Task Create_SameIdempotencyKeyTwice_AddsTheClientOnceAndReplaysTheAnswer()
    {
        using var client = Administrator();
        var body = ClientBody.Registered();
        var key = Guid.CreateVersion7().ToString();

        using var first = await ClientsApi.PostAsync(client, body, key);
        using var second = await ClientsApi.PostAsync(client, body, key);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.Equal("true", Assert.Single(second.Headers.GetValues(ClientsApi.IdempotencyReplayedHeader)));
        var created = await ClientsApi.ReadAsync<ClientResponse>(first);
        Assert.Equal(created, await ClientsApi.ReadAsync<ClientResponse>(second));
        var page = await ClientsApi.ListAsync(client, $"filter={ClientsApi.Filter($"text:contains:{body.LegalName}")}");
        Assert.Equal(created.Id, Assert.Single(page.Items).Id);
    }

    [Fact]
    public async Task Get_CreatedClient_ReturnsItAtItsLocation()
    {
        using var client = Administrator();
        using var created = await ClientsApi.PostAsync(client, ClientBody.Registered());
        var added = await ClientsApi.ReadAsync<ClientResponse>(created);

        using var response = await client.GetAsync(created.Headers.Location, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(added, await ClientsApi.ReadAsync<ClientResponse>(response));
    }

    [Fact]
    public async Task Get_UnknownId_Returns404NotFound()
    {
        using var client = Administrator();

        using var response = await ClientsApi.GetAsync(client, Guid.CreateVersion7());

        await ClientsApi.AssertProblemAsync(response, HttpStatusCode.NotFound, "client.not-found");
    }

    private HttpClient Administrator() => factory.CreateClient().AsUser(TestUsers.Administrator);
}

using System.Net;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.Modules.Clients.Core.Clients.Endpoints.Responses;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Clients;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;

public sealed class ClientImportTests(ErpApiFactory factory) : IClassFixture<ErpApiFactory>
{
    private const int MaxRows = 500;

    [Fact]
    public async Task Import_ClientsOfEveryKind_AddsEachOneAsIfItWasAddedByHand()
    {
        using var client = Administrator();
        var file = ClientBody.UniqueName("File");
        var registered = ClientBody.Registered() with
        {
            LegalName = $"{file}  1 ",
            TradeName = "Sahyadri",
            AddressLine2 = "Near the bus stand",
            PostalCode = "411 001",
            InvoiceEmail = "accounts@example.com",
            PhoneNumber = "98765 43210",
            PaymentDays = 45,
            Tan = "pnea12345b",
            TaxDeduction = "technicalServices",
        };

        using var response = await ClientsApi.ImportAsync(
            client,
            registered,
            ClientBody.Unregistered() with { LegalName = $"{file} 2", TaxDeduction = "nothing" },
            ClientBody.SpecialEconomicZone() with { LegalName = $"{file} 3" },
            ClientBody.Overseas() with { LegalName = $"{file} 4" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new ImportedClientsResponse(4, 0), await ClientsApi.ReadAsync<ImportedClientsResponse>(response));
        var added = await ClientsOfAsync(client, file);
        Assert.Equal(
            [
                ($"{file} 1", ClientKind.Registered, ClientTaxDeduction.TechnicalServices, "Maharashtra", "INR"),
                ($"{file} 2", ClientKind.Unregistered, ClientTaxDeduction.Nothing, "Maharashtra", "INR"),
                ($"{file} 3", ClientKind.SpecialEconomicZone, null, "Maharashtra", "INR"),
                ($"{file} 4", ClientKind.Overseas, (ClientTaxDeduction?)null, null, "USD"),
            ],
            added.Select(one => (one.LegalName, one.Kind, one.TaxDeduction, one.StateName, one.Currency)));
        var first = added[0];
        Assert.Equal((registered.Gstin, "Sahyadri", "12 Station Road", "Near the bus stand", "Pune", "411001"), (first.Gstin, first.TradeName, first.AddressLine1, first.AddressLine2, first.City, first.PostalCode));
        Assert.Equal(("accounts@example.com", "+919876543210", 45, "PNEA12345B", ClientStatus.Active), (first.InvoiceEmail, first.PhoneNumber, first.PaymentDays, first.Tan, first.Status));
        foreach (var one in added)
        {
            var change = Assert.Single(await ClientsApi.ChangesOfAsync(client, one.Id));
            Assert.Equal((ChangeOperation.Created, ClientsApi.ChangeKey, one.LegalName, TestUsers.Administrator.ObjectId), (change.Operation, change.EntityType, change.SubjectName, change.ActorId));
        }
    }

    [Fact]
    public async Task Import_RowsOfClientsTheCompanyHas_LeavesThemAsTheyAreAndAddsTheOthers()
    {
        using var client = Administrator();
        var file = ClientBody.UniqueName("File");
        var held = ClientBody.Registered() with { LegalName = $"{file} held" };
        var existing = await ClientsApi.CreateAsync(client, held);

        using var response = await ClientsApi.ImportAsync(
            client,
            held with { LegalName = $"{file} renamed", Gstin = held.Gstin!.ToLowerInvariant(), PaymentDays = 90 },
            ClientBody.Registered() with { LegalName = $"{file} new" });

        Assert.Equal(new ImportedClientsResponse(1, 1), await ClientsApi.ReadAsync<ImportedClientsResponse>(response));
        var clients = await ClientsOfAsync(client, file);
        Assert.Equal([$"{file} held", $"{file} new"], clients.Select(one => one.LegalName));
        Assert.Equal(existing, clients[0]);
    }

    [Fact]
    public async Task Import_RowsThatBreakARule_AddsNoClientAndKeysEveryProblemByItsRow()
    {
        using var client = Administrator();
        var file = ClientBody.UniqueName("File");
        var good = ClientBody.Registered() with { LegalName = $"{file} good" };

        using var response = await ClientsApi.ImportAsync(
            client,
            good,
            ClientBody.Registered("28") with { LegalName = $"{file} of no State" },
            good with { LegalName = $"{file} again" },
            ClientBody.Unregistered() with { LegalName = $"{file} without a PIN code", PostalCode = null },
            ClientBody.Overseas() with { LegalName = $"{file} abroad", TaxDeduction = "contractWork" });

        var problem = await ClientsApi.AssertRefusedAsync(response, "client.import-refused");
        Assert.Equal(["clients[1].gstin", "clients[2].gstin", "clients[3].postalCode", "clients[4].taxDeduction"], problem.Errors.Keys.Order(StringComparer.Ordinal));
        Assert.Contains("Row 1", Assert.Single(problem.Errors["clients[2].gstin"]), StringComparison.Ordinal);
        Assert.Empty(await ClientsOfAsync(client, file));

        using var corrected = await ClientsApi.ImportAsync(client, good, ClientBody.Unregistered() with { LegalName = $"{file} with a PIN code" });
        Assert.Equal(new ImportedClientsResponse(2, 0), await ClientsApi.ReadAsync<ImportedClientsResponse>(corrected));
    }

    [Fact]
    public async Task Import_SameIdempotencyKeyTwice_AddsTheClientsOnceAndReplaysTheAnswer()
    {
        using var client = Administrator();
        var file = ClientBody.UniqueName("File");
        ClientBody[] rows = [ClientBody.Overseas() with { LegalName = file }];
        var key = Guid.CreateVersion7().ToString();

        using var first = await ClientsApi.ImportAsync(client, rows, key);
        using var second = await ClientsApi.ImportAsync(client, rows, key);

        Assert.Equal(new ImportedClientsResponse(1, 0), await ClientsApi.ReadAsync<ImportedClientsResponse>(first));
        Assert.Equal(new ImportedClientsResponse(1, 0), await ClientsApi.ReadAsync<ImportedClientsResponse>(second));
        Assert.Equal("true", Assert.Single(second.Headers.GetValues(ClientsApi.IdempotencyReplayedHeader)));
        Assert.Single(await ClientsOfAsync(client, file));
    }

    [Fact]
    public async Task Import_OneFileTwiceAtTheSameMoment_AddsItsClientOnce()
    {
        using var client = Administrator();
        var file = ClientBody.UniqueName("File");
        var row = ClientBody.Registered() with { LegalName = file };

        var answers = await Task.WhenAll(ClientsApi.ImportAsync(client, row), ClientsApi.ImportAsync(client, row));

        var imported = new List<ImportedClientsResponse>();
        foreach (var answer in answers)
        {
            using (answer)
            {
                imported.Add(await ClientsApi.ReadAsync<ImportedClientsResponse>(answer));
            }
        }

        Assert.Equal([new ImportedClientsResponse(0, 1), new ImportedClientsResponse(1, 0)], imported.OrderBy(answer => answer.Added));
        Assert.Single(await ClientsOfAsync(client, file));
    }

    [Fact]
    public async Task Import_GstinOfADeletedClient_AddsTheClientAgain()
    {
        using var client = Administrator();
        var body = ClientBody.Registered() with { LegalName = ClientBody.UniqueName("File") };
        var deleted = await ClientsApi.CreateAsync(client, body);
        using (var deletion = await ClientsApi.DeleteAsync(client, deleted.Id))
        {
            Assert.Equal(HttpStatusCode.NoContent, deletion.StatusCode);
        }

        using var response = await ClientsApi.ImportAsync(client, body);

        Assert.Equal(new ImportedClientsResponse(1, 0), await ClientsApi.ReadAsync<ImportedClientsResponse>(response));
        Assert.NotEqual(deleted.Id, Assert.Single(await ClientsOfAsync(client, body.LegalName)).Id);
    }

    [Fact]
    public async Task Check_RowsOfEverySort_SaysWhatAnImportWouldDoAndStoresNothing()
    {
        using var client = Administrator();
        var file = ClientBody.UniqueName("File");
        var held = ClientBody.Registered() with { LegalName = $"{file} held" };
        await ClientsApi.CreateAsync(client, held);

        using var response = await ClientsApi.CheckImportAsync(
            client,
            ClientBody.Registered() with { LegalName = $"{file} new" },
            held with { LegalName = $"{file} renamed" },
            ClientBody.Unregistered() with { LegalName = $"{file} of no State", StateCode = "25" },
            ClientBody.Overseas() with { LegalName = $"{file} of no country", CountryCode = "ZZ" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var check = await ClientsApi.ReadAsync<CheckedClientImportResponse>(response);
        Assert.Equal(new KnownClientResponse(1, $"{file} held"), Assert.Single(check.Known));
        Assert.Equal([(2, "stateCode"), (3, "countryCode")], check.Problems.Select(problem => (problem.Row, problem.Member)));
        Assert.All(check.Problems, problem => Assert.NotEmpty(problem.Message));
        Assert.Equal([$"{file} held"], (await ClientsOfAsync(client, file)).Select(one => one.LegalName));
    }

    [Fact]
    public async Task Check_RowOfAClientTheCompanyHasThatBreaksARule_TellsItsMistake()
    {
        using var client = Administrator();
        var held = ClientBody.Registered();
        await ClientsApi.CreateAsync(client, held);

        using var response = await ClientsApi.CheckImportAsync(client, held with { PostalCode = null });

        var check = await ClientsApi.ReadAsync<CheckedClientImportResponse>(response);
        Assert.Empty(check.Known);
        var problem = Assert.Single(check.Problems);
        Assert.Equal((0, "postalCode"), (problem.Row, problem.Member));
    }

    [Fact]
    public async Task ImportAndCheck_AsManyRowsAsAFileMayHold_AreAnsweredInOneGo()
    {
        using var client = Administrator();
        var file = ClientBody.UniqueName("File");
        var rows = Enumerable.Range(1, MaxRows)
            .Select(row => (row % 2 == 0 ? ClientBody.Registered() : ClientBody.Overseas()) with { LegalName = $"{file} {row:000}" })
            .ToArray();

        using var before = await ClientsApi.CheckImportAsync(client, rows);
        using var imported = await ClientsApi.ImportAsync(client, rows);
        using var after = await ClientsApi.CheckImportAsync(client, rows);

        var expected = await ClientsApi.ReadAsync<CheckedClientImportResponse>(before);
        Assert.Empty(expected.Known);
        Assert.Empty(expected.Problems);
        Assert.Equal(new ImportedClientsResponse(MaxRows, 0), await ClientsApi.ReadAsync<ImportedClientsResponse>(imported));
        Assert.Equal(MaxRows, (await ClientsApi.ListAsync(client, $"pageSize=1&filter={ClientsApi.Filter($"text:contains:{file}")}")).TotalCount);
        var known = (await ClientsApi.ReadAsync<CheckedClientImportResponse>(after)).Known;
        Assert.Equal(rows.Select((row, index) => (row, index)).Where(pair => pair.row.Gstin is not null).Select(pair => (pair.index, pair.row.LegalName!)), known.Select(row => (row.Row, row.LegalName)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ImportAndCheck_RowsWithoutWhatEveryClientHas_Return400KeyedByTheirFields(bool check)
    {
        using var client = Administrator();

        using var response = await SendAsync(client, check, ClientBody.Unregistered() with { LegalName = " ", PaymentDays = null }, null, ClientBody.Overseas() with { City = new string('x', 101) });

        var problem = await ClientsApi.AssertRefusedAsync(response, "request.invalid");
        Assert.Equal(["clients[0].legalName", "clients[0].paymentDays", "clients[1]", "clients[2].city"], problem.Errors.Keys.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(false, MaxRows + 1)]
    [InlineData(true, 0)]
    [InlineData(true, MaxRows + 1)]
    public async Task ImportAndCheck_NoRowOrMoreThanFiveHundred_Return400KeyedByClients(bool check, int rows)
    {
        using var client = Administrator();

        using var response = await SendAsync(client, check, [.. Enumerable.Range(0, rows).Select(_ => ClientBody.Unregistered())]);

        var problem = await ClientsApi.AssertRefusedAsync(response, "request.invalid");
        Assert.Equal("clients", Assert.Single(problem.Errors.Keys));
    }

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, bool check, params ClientBody?[] rows) =>
        check ? ClientsApi.CheckImportAsync(client, rows) : ClientsApi.ImportAsync(client, rows);

    private static async Task<IReadOnlyList<ClientResponse>> ClientsOfAsync(HttpClient client, string file) =>
        (await ClientsApi.ListAsync(client, $"filter={ClientsApi.Filter($"text:contains:{file}")}")).Items;

    private HttpClient Administrator() => factory.CreateClient().AsUser(TestUsers.Administrator);
}

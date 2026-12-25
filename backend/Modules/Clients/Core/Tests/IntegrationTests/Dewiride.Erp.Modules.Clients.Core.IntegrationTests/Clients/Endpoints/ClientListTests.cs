using System.Net;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;

public sealed class ClientListTests(ErpApiFactory factory) : IClassFixture<ErpApiFactory>
{
    [Fact]
    public async Task List_SearchedByPartOfANameOrGstin_ReturnsTheClientItFinds()
    {
        using var client = Administrator();
        var trade = Guid.CreateVersion7().ToString("N");
        var body = ClientBody.Registered() with { TradeName = $"Trading as {trade}" };
        var created = await ClientsApi.CreateAsync(client, body);
        await ClientsApi.CreateAsync(client, ClientBody.Registered());

        foreach (var text in new[] { body.LegalName!, trade, body.Gstin![2..].ToLowerInvariant() })
        {
            var page = await ClientsApi.ListAsync(client, $"filter={ClientsApi.Filter($"text:contains:{text}")}");

            Assert.Equal(created, Assert.Single(page.Items));
            Assert.Equal(1, page.TotalCount);
        }
    }

    [Fact]
    public async Task List_FilteredByKindAndStatus_ReturnsOnlyTheClientsOfBoth()
    {
        using var client = Administrator();
        var probe = Guid.CreateVersion7().ToString("N");
        var registered = await ClientsApi.CreateAsync(client, ClientBody.Registered() with { LegalName = $"A {probe}" });
        var active = await ClientsApi.CreateAsync(client, ClientBody.Overseas() with { LegalName = $"B {probe}" });
        var left = await ClientsApi.CreateAsync(client, ClientBody.Overseas() with { LegalName = $"C {probe}" });
        using (var response = await ClientsApi.ChangeStatusAsync(client, left.Id, "inactive", left.Version))
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        Assert.Equal([registered.Id, active.Id, left.Id], await IdsAsync(client, $"text:contains:{probe}"));
        Assert.Equal([active.Id, left.Id], await IdsAsync(client, $"text:contains:{probe};kind:eq:overseas"));
        Assert.Equal([left.Id], await IdsAsync(client, $"text:contains:{probe};kind:eq:overseas;status:eq:inactive"));
    }

    [Fact]
    public async Task List_WithoutASort_ReturnsTheClientsByLegalNameWhateverOrderTheyWereAddedIn()
    {
        using var client = Administrator();
        var probe = Guid.CreateVersion7().ToString("N");
        var second = await ClientsApi.CreateAsync(client, ClientBody.Registered() with { LegalName = $"B {probe}" });
        var first = await ClientsApi.CreateAsync(client, ClientBody.Registered() with { LegalName = $"A {probe}" });

        var page = await ClientsApi.ListAsync(client, $"filter={ClientsApi.Filter($"text:contains:{probe}")}");

        Assert.Equal([first.Id, second.Id], page.Items.Select(item => item.Id));
    }

    [Theory]
    [InlineData("legalName")]
    [InlineData("kind")]
    [InlineData("gstin")]
    [InlineData("paymentDays")]
    [InlineData("status")]
    public async Task List_SortedByAColumn_ReturnsTheClientsInThatOrderBothWays(string column)
    {
        using var client = Administrator();
        var probe = Guid.CreateVersion7().ToString("N");
        var first = await ClientsApi.CreateAsync(client, ClientBody.Registered("07") with { LegalName = $"A {probe}", PaymentDays = 15 });
        var last = await ClientsApi.CreateAsync(client, ClientBody.SpecialEconomicZone() with { LegalName = $"B {probe}", PaymentDays = 60 });
        using (var response = await ClientsApi.ChangeStatusAsync(client, last.Id, "inactive", last.Version))
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        var filter = ClientsApi.Filter($"text:contains:{probe}");
        var ascending = await ClientsApi.ListAsync(client, $"sort={column}:asc&filter={filter}");
        var descending = await ClientsApi.ListAsync(client, $"sort={column}:desc&filter={filter}");

        Assert.Equal([first.Id, last.Id], ascending.Items.Select(item => item.Id));
        Assert.Equal([last.Id, first.Id], descending.Items.Select(item => item.Id));
    }

    [Theory]
    [InlineData("?sort=createdAt:asc")]
    [InlineData("?filter=invoiceEmail%3Aeq%3Aaccounts")]
    public async Task List_FieldItDoesNotSortOrFilterBy_Returns400InvalidField(string query)
    {
        using var client = Administrator();

        using var response = await client.GetAsync(ClientsApi.Path(query), TestContext.Current.CancellationToken);

        await ClientsApi.AssertProblemAsync(response, HttpStatusCode.BadRequest, "query.invalid-field");
    }

    private static async Task<IEnumerable<Guid>> IdsAsync(HttpClient client, string filter) =>
        (await ClientsApi.ListAsync(client, $"filter={ClientsApi.Filter(filter)}")).Items.Select(item => item.Id);

    private HttpClient Administrator() => factory.CreateClient().AsUser(TestUsers.Administrator);
}

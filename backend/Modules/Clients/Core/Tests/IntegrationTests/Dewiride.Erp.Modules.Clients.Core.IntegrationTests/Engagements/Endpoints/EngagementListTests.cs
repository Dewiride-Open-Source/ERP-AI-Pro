using System.Net;
using Dewiride.Erp.BuildingBlocks.Kernel.Time;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Engagements;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Contacts.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Shared;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Engagements.Endpoints;

public sealed class EngagementListTests(ErpApiFactory factory) : IClassFixture<ErpApiFactory>
{
    [Fact]
    public async Task List_ContractsOfAClient_PutsRunningOnesFirstThenThoseNotStartedThenEndedOnesAndNoOtherClients()
    {
        using var client = Administrator();
        var today = IndianStandardTime.Today(TimeProvider.System);
        var clientId = await ContactsApi.ClientAsync(client);
        var person = (await CompanyApi.RegisterPersonAsync(client, "Anita Rao", CompanyApi.UniqueWorkEmail())).Id;
        var designation = await CompanyApi.AddDesignationAsync(client, "Developer");
        var price = EngagementBody.FixedPrice(person);
        var milestones = EngagementBody.InMilestones(
            person,
            new MilestoneBody(Id: null, "Design approved", 75_000.25m, today),
            new MilestoneBody(Id: null, "Site live", 175_000m, today));
        await EngagementsApi.CreateAsync(client, clientId, price with { Name = "Ended", StartsOn = today.AddDays(-90), EndsOn = today.AddDays(-1) });
        await EngagementsApi.CreateAsync(client, clientId, milestones with { Name = "Starts later", StartsOn = today.AddDays(1), EndsOn = null });
        await EngagementsApi.CreateAsync(client, clientId, EngagementBody.TimeWorked(person, new RateBody(designation.Id, "hour", 2_500m, today.AddDays(-60))) with { Name = "Running without an end", StartsOn = today.AddDays(-60), EndsOn = null });
        await EngagementsApi.CreateAsync(client, clientId, EngagementBody.Monthly(person) with { Name = "Ends today", StartsOn = today.AddDays(-5), EndsOn = today });
        await EngagementsApi.CreateAsync(client, await ContactsApi.ClientAsync(client), price with { Name = "Of another client" });

        var listed = (await EngagementsApi.ListAsync(client, clientId)).Items;

        Assert.Equal(
            [
                ("Ends today", EngagementState.Running, EngagementBilling.Monthly, 40_000.50m),
                ("Running without an end", EngagementState.Running, EngagementBilling.TimeWorked, null),
                ("Starts later", EngagementState.NotStarted, EngagementBilling.Milestones, 250_000.25m),
                ("Ended", EngagementState.Ended, EngagementBilling.FixedPrice, 250_000m),
            ],
            listed.Select(engagement => (engagement.Name, engagement.State, engagement.Billing, engagement.Amount)));
        Assert.All(listed, engagement => Assert.Equal(("INR", "Anita Rao"), (engagement.Currency, engagement.ResponsibleName)));
    }

    [Fact]
    public async Task List_SortedPagedAndFilteredByName_FollowsTheListRequest()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var body = EngagementBody.FixedPrice((await CompanyApi.RegisterPersonAsync(client, "Anita Rao", CompanyApi.UniqueWorkEmail())).Id);
        foreach (var name in new[] { "Website", "App", "Support of the app" })
        {
            await EngagementsApi.CreateAsync(client, clientId, body with { Name = name });
        }

        var second = await EngagementsApi.ListAsync(client, clientId, "?sort=name:asc&page=2&pageSize=2");
        var found = await EngagementsApi.ListAsync(client, clientId, $"?sort=name:desc&filter={ClientsApi.Filter("name:contains:app")}");

        Assert.Equal((3L, 2), (second.TotalCount, second.TotalPages));
        Assert.Equal("Website", Assert.Single(second.Items).Name);
        Assert.Equal(["Support of the app", "App"], found.Items.Select(engagement => engagement.Name));
    }

    [Theory]
    [InlineData("?sort=amount:asc", "query.invalid-field")]
    [InlineData("?filter=state:eq:running", "query.invalid-field")]
    [InlineData("?pageSize=201", "query.invalid-page")]
    public async Task List_QueryOutsideTheAllowLists_AnswersTheQueryErrorCode(string query, string code)
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);

        using var response = await client.GetAsync(EngagementsApi.Path(clientId, query), TestContext.Current.CancellationToken);

        await ClientsApi.AssertProblemAsync(response, HttpStatusCode.BadRequest, code);
    }

    private HttpClient Administrator() => factory.CreateClient().AsUser(TestUsers.Administrator);
}

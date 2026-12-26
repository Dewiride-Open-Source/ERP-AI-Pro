using System.Net;
using System.Text.Json.Nodes;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Engagements;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Endpoints.Responses;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Contacts.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Shared;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Engagements.Endpoints;

public sealed class EngagementCreationTests(ErpApiFactory factory) : IClassFixture<ErpApiFactory>
{
    [Fact]
    public async Task Create_ContractAtAFixedPrice_ReturnsItWithItsLocationAndEveryDetailTidied()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var person = await PersonAsync(client);
        var orderDate = EngagementBody.FirstDay.AddDays(-10);
        var body = EngagementBody.FixedPrice(person.Id) with { Name = "  Website \t rebuild ", OrderNumber = " PO-2027/14 ", OrderDate = orderDate, ReminderDays = 30 };

        using var response = await EngagementsApi.PostAsync(client, clientId, body);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await ClientsApi.ReadAsync<EngagementResponse>(response);
        Assert.Equal(EngagementsApi.Path(clientId, $"/{created.Id}"), response.Headers.Location);
        Assert.Equal((7, "Website rebuild"), (created.Id.Version, created.Name));
        Assert.Equal((EngagementBody.FirstDay, EngagementBody.LastDay, EngagementState.Running), (created.StartsOn, created.EndsOn, created.State));
        Assert.Equal((EngagementBilling.FixedPrice, "INR", 250_000m), (created.Billing, created.Currency, created.Amount));
        Assert.Equal(("PO-2027/14", orderDate, 30), (created.OrderNumber, created.OrderDate, created.ReminderDays));
        Assert.Equal((person.Id, "Anita Rao", true), (created.ResponsibleId, created.ResponsibleName, created.ResponsibleActive));
        Assert.Empty(created.Rates);
        Assert.Empty(created.Milestones);
        EngagementsApi.AssertSame(created, await EngagementsApi.ReadAsync(client, clientId, created.Id));
    }

    [Fact]
    public async Task Create_OnlyWhatIsRequired_HasNoEndNoOrderAndNoReminder()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);

        var created = await EngagementsApi.CreateAsync(client, clientId, EngagementBody.Monthly((await PersonAsync(client)).Id) with { EndsOn = null });

        Assert.Equal((EngagementBilling.Monthly, 40_000.50m), (created.Billing, created.Amount));
        Assert.Equal((null, null, null, null), (created.EndsOn, created.OrderNumber, created.OrderDate, created.ReminderDays));
    }

    [Fact]
    public async Task Create_ContractBilledByTheTimeWorked_ReturnsItsRatesByDesignationAndThenByDay()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var developer = await CompanyApi.AddDesignationAsync(client, "Developer");
        var architect = await CompanyApi.AddDesignationAsync(client, "Architect");
        var later = EngagementBody.FirstDay.AddDays(60);
        var body = EngagementBody.TimeWorked(
            (await PersonAsync(client)).Id,
            new RateBody(developer.Id, "hour", 2_750.50m, later),
            new RateBody(developer.Id, "hour", 2_500m, EngagementBody.FirstDay),
            new RateBody(architect.Id, "day", 18_000m, EngagementBody.FirstDay));

        var created = await EngagementsApi.CreateAsync(client, clientId, body);

        Assert.Equal((EngagementBilling.TimeWorked, null), (created.Billing, created.Amount));
        Assert.Equal(
            [
                new EngagementRateResponse(architect.Id, architect.Name, EngagementRateUnit.Day, 18_000m, EngagementBody.FirstDay),
                new EngagementRateResponse(developer.Id, developer.Name, EngagementRateUnit.Hour, 2_500m, EngagementBody.FirstDay),
                new EngagementRateResponse(developer.Id, developer.Name, EngagementRateUnit.Hour, 2_750.50m, later),
            ],
            created.Rates);
        EngagementsApi.AssertSame(created, await EngagementsApi.ReadAsync(client, clientId, created.Id));
    }

    [Fact]
    public async Task Create_ContractBilledByMilestones_ReturnsThemByTheDayTheyAreExpected()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var body = EngagementBody.InMilestones(
            (await PersonAsync(client)).Id,
            new MilestoneBody(Id: null, " Site  live ", 175_000m, EngagementBody.LastDay),
            new MilestoneBody(Id: null, "Design approved", 75_000m, EngagementBody.FirstDay.AddDays(40)));

        var created = await EngagementsApi.CreateAsync(client, clientId, body);

        Assert.Equal((EngagementBilling.Milestones, null), (created.Billing, created.Amount));
        Assert.Equal(
            [("Design approved", 75_000m, EngagementBody.FirstDay.AddDays(40)), ("Site live", 175_000m, EngagementBody.LastDay)],
            created.Milestones.Select(milestone => (milestone.Name, milestone.Amount, milestone.ExpectedOn)));
        Assert.All(created.Milestones, milestone => Assert.Equal(7, milestone.Id.Version));
        EngagementsApi.AssertSame(created, await EngagementsApi.ReadAsync(client, clientId, created.Id));
    }

    [Fact]
    public async Task Create_ForAClientBilledInAnotherCurrencySince_KeepsTheCurrencyItWasAgreedIn()
    {
        using var client = Administrator();
        var body = ClientBody.Overseas();
        var overseas = await ClientsApi.CreateAsync(client, body);
        var engagement = EngagementBody.FixedPrice((await PersonAsync(client)).Id);
        var inDollars = await EngagementsApi.CreateAsync(client, overseas.Id, engagement);
        using (var changed = await ClientsApi.ChangeAsync(client, overseas.Id, body with { Currency = "EUR" }, overseas.Version))
        {
            Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        }

        var inEuros = await EngagementsApi.CreateAsync(client, overseas.Id, engagement);
        var repriced = await EngagementsApi.ChangeAsync(client, overseas.Id, inDollars, engagement with { Amount = 260_000m });

        Assert.Equal(("USD", "EUR"), (inDollars.Currency, inEuros.Currency));
        Assert.Equal(("USD", 260_000m), (repriced.Currency, repriced.Amount));
    }

    [Fact]
    public async Task Create_RetriedWithItsIdempotencyKey_AnswersTheSameContractAndRecordsItOnce()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var body = EngagementBody.FixedPrice((await PersonAsync(client)).Id);
        var key = Guid.CreateVersion7().ToString();

        using var first = await EngagementsApi.PostAsync(client, clientId, body, key);
        using var second = await EngagementsApi.PostAsync(client, clientId, body, key);

        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.True(second.Headers.Contains(ClientsApi.IdempotencyReplayedHeader));
        EngagementsApi.AssertSame(await ClientsApi.ReadAsync<EngagementResponse>(first), await ClientsApi.ReadAsync<EngagementResponse>(second));
        Assert.Single((await EngagementsApi.ListAsync(client, clientId)).Items);
    }

    [Theory]
    [InlineData("""{ "name": null }""", "name")]
    [InlineData("""{ "startsOn": null }""", "startsOn")]
    [InlineData("""{ "responsibleId": null }""", "responsibleId")]
    [InlineData("""{ "orderNumber": "12345678901234567" }""", "orderNumber")]
    [InlineData("""{ "reminderDays": 366 }""", "reminderDays")]
    [InlineData("""{ "rates": [null] }""", "rates")]
    [InlineData("""{ "milestones": [null] }""", "milestones")]
    [InlineData("""{ "rates": [{ "unit": "hour", "amount": 1, "effectiveFrom": "2027-01-04" }] }""", "rates[0].designationId")]
    [InlineData("""{ "rates": [{ "designationId": "01a2b22c-6afc-710e-a753-e298aeec861f", "unit": "hour", "effectiveFrom": "2027-01-04" }] }""", "rates[0].amount")]
    [InlineData("""{ "rates": [{ "designationId": "01a2b22c-6afc-710e-a753-e298aeec861f", "unit": "hour", "amount": 1 }] }""", "rates[0].effectiveFrom")]
    [InlineData("""{ "milestones": [{ "name": " ", "amount": 1, "expectedOn": "2027-01-04" }] }""", "milestones[0].name")]
    [InlineData("""{ "milestones": [{ "name": "Site live", "expectedOn": "2027-01-04" }] }""", "milestones[0].amount")]
    [InlineData("""{ "milestones": [{ "name": "Site live", "amount": 1 }] }""", "milestones[0].expectedOn")]
    public async Task Create_RequestThatBreaksARule_Returns400KeyedByTheMember(string change, string member)
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var request = EngagementsApi.JsonOf(EngagementBody.FixedPrice(Guid.CreateVersion7()));
        foreach (var (name, value) in JsonNode.Parse(change)!.AsObject())
        {
            request[name] = value?.DeepClone();
        }

        using var response = await EngagementsApi.PostAsync(client, clientId, request);

        await ClientsApi.AssertInvalidAsync(response, "request.invalid", member);
    }

    [Theory]
    [InlineData("billing", "weekly")]
    [InlineData("billing", 1)]
    [InlineData("startsOn", "31 January 2027")]
    public async Task Create_ValueTheRequestCannotHold_Returns400Malformed(string member, object value)
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var request = EngagementsApi.JsonOf(EngagementBody.FixedPrice(Guid.CreateVersion7()));
        request[member] = JsonValue.Create(value);

        using var response = await EngagementsApi.PostAsync(client, clientId, request);

        await ClientsApi.AssertProblemAsync(response, HttpStatusCode.BadRequest, "request.malformed");
    }

    [Fact]
    public async Task Create_WithoutAWayOfBilling_Returns400KeyedByBilling()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var request = EngagementsApi.JsonOf(EngagementBody.FixedPrice(Guid.CreateVersion7()));
        request.Remove("billing");

        using var response = await EngagementsApi.PostAsync(client, clientId, request);

        await ClientsApi.AssertInvalidAsync(response, "request.invalid", "billing");
    }

    [Fact]
    public async Task Create_MoreRowsThanTheMost_Returns400KeyedByTheirList()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var rates = Enumerable.Range(0, 101).Select(day => new RateBody(Guid.CreateVersion7(), "hour", 1m, EngagementBody.FirstDay.AddDays(day))).ToList();
        var milestones = Enumerable.Range(0, 101).Select(day => new MilestoneBody(Id: null, $"Part {day}", 1m, EngagementBody.FirstDay.AddDays(day))).ToList();

        using var byTime = await EngagementsApi.PostAsync(client, clientId, EngagementBody.TimeWorked(Guid.CreateVersion7(), rates));
        using var byMilestones = await EngagementsApi.PostAsync(client, clientId, EngagementBody.InMilestones(Guid.CreateVersion7(), milestones));

        await ClientsApi.AssertInvalidAsync(byTime, "request.invalid", "rates");
        await ClientsApi.AssertInvalidAsync(byMilestones, "request.invalid", "milestones");
    }

    [Fact]
    public async Task Create_TermsThatDoNotFitTogether_Returns400KeyedByTheFieldThatDoesNot()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var person = await PersonAsync(client);
        var designation = await CompanyApi.AddDesignationAsync(client, "Developer");
        var rate = new RateBody(designation.Id, "hour", 2_500m, EngagementBody.FirstDay);

        using var early = await EngagementsApi.PostAsync(client, clientId, EngagementBody.FixedPrice(person.Id) with { EndsOn = EngagementBody.FirstDay.AddDays(-1) });
        using var unpriced = await EngagementsApi.PostAsync(client, clientId, EngagementBody.FixedPrice(person.Id) with { Amount = null });
        using var twice = await EngagementsApi.PostAsync(client, clientId, EngagementBody.TimeWorked(person.Id, rate, rate with { Unit = "day" }));

        await ClientsApi.AssertInvalidAsync(early, "engagement.ends-before-start", "endsOn");
        await ClientsApi.AssertInvalidAsync(unpriced, "engagement.amount-required", "amount");
        await ClientsApi.AssertInvalidAsync(twice, "engagement.rate-twice", "rates[1].effectiveFrom");
        Assert.Empty((await EngagementsApi.ListAsync(client, clientId)).Items);
    }

    [Fact]
    public async Task Create_PersonWhoIsNotActive_Returns400KeyedByResponsibleId()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var left = await PersonAsync(client);
        await CompanyApi.DeactivateAsync(client, left);

        foreach (var id in new[] { left.Id, Guid.CreateVersion7() })
        {
            using var response = await EngagementsApi.PostAsync(client, clientId, EngagementBody.FixedPrice(id));

            await ClientsApi.AssertInvalidAsync(response, "engagement.responsible-not-active", "responsibleId");
        }
    }

    [Fact]
    public async Task Create_RateOfADesignationTheCompanyDoesNotHave_Returns400KeyedByTheDesignation()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var person = await PersonAsync(client);
        var known = new RateBody((await CompanyApi.AddDesignationAsync(client, "Developer")).Id, "hour", 2_500m, EngagementBody.FirstDay);
        var deleted = await CompanyApi.AddDesignationAsync(client, "Tester");
        await CompanyApi.DeleteDesignationAsync(client, deleted);

        foreach (var id in new[] { deleted.Id, Guid.CreateVersion7() })
        {
            using var response = await EngagementsApi.PostAsync(client, clientId, EngagementBody.TimeWorked(person.Id, known, known with { DesignationId = id }));

            await ClientsApi.AssertInvalidAsync(response, "engagement.designation-unknown", "rates[1].designationId");
        }
    }

    [Fact]
    public async Task Create_ForAClientNobodyKeeps_Returns404ClientNotFound()
    {
        using var client = Administrator();

        using var response = await EngagementsApi.PostAsync(client, Guid.CreateVersion7(), EngagementBody.FixedPrice((await PersonAsync(client)).Id));

        await ClientsApi.AssertProblemAsync(response, HttpStatusCode.NotFound, "client.not-found");
    }

    private static Task<RegisteredPerson> PersonAsync(HttpClient administrator) => CompanyApi.RegisterPersonAsync(administrator, "Anita Rao", CompanyApi.UniqueWorkEmail());

    private HttpClient Administrator() => factory.CreateClient().AsUser(TestUsers.Administrator);
}

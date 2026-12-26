using System.Net;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Engagements;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Contacts.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Shared;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Engagements.Endpoints;

public sealed class EngagementChangeTests(ErpApiFactory factory) : IClassFixture<ErpApiFactory>
{
    [Fact]
    public async Task Change_EveryDetail_ReplacesThemAll()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var person = await PersonAsync(client, "Anita Rao");
        var other = await PersonAsync(client, "Rahul Shah");
        var created = await EngagementsApi.CreateAsync(client, clientId, EngagementBody.FixedPrice(person.Id));
        var body = EngagementBody.Monthly(other.Id) with
        {
            Name = "Support",
            StartsOn = EngagementBody.FirstDay.AddDays(1),
            EndsOn = null,
            OrderNumber = "PO-15",
            OrderDate = EngagementBody.FirstDay,
            ReminderDays = 0,
        };

        var changed = await EngagementsApi.ChangeAsync(client, clientId, created, body);

        Assert.NotEqual(created.Version, changed.Version);
        Assert.Equal((created.Id, "Support", EngagementBody.FirstDay.AddDays(1), null), (changed.Id, changed.Name, changed.StartsOn, changed.EndsOn));
        Assert.Equal((EngagementBilling.Monthly, 40_000.50m), (changed.Billing, changed.Amount));
        Assert.Equal(("PO-15", EngagementBody.FirstDay, 0), (changed.OrderNumber, changed.OrderDate, changed.ReminderDays));
        Assert.Equal((other.Id, "Rahul Shah"), (changed.ResponsibleId, changed.ResponsibleName));
        EngagementsApi.AssertSame(changed, await EngagementsApi.ReadAsync(client, clientId, created.Id));
    }

    [Fact]
    public async Task Change_RatesAlone_ReplacesThemAndGivesTheContractANewVersion()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var person = await PersonAsync(client, "Anita Rao");
        var developer = await CompanyApi.AddDesignationAsync(client, "Developer");
        var tester = await CompanyApi.AddDesignationAsync(client, "Tester");
        var kept = new RateBody(developer.Id, "hour", 2_500m, EngagementBody.FirstDay);
        var dropped = new RateBody(developer.Id, "hour", 2_750m, EngagementBody.FirstDay.AddDays(60));
        var added = new RateBody(tester.Id, "day", 12_000m, EngagementBody.FirstDay);
        var body = EngagementBody.TimeWorked(person.Id, kept, dropped);
        var created = await EngagementsApi.CreateAsync(client, clientId, body);

        var changed = await EngagementsApi.ChangeAsync(client, clientId, created, body with { Rates = [added, kept with { Amount = 2_600m }] });
        using var stale = await EngagementsApi.PutAsync(client, clientId, created.Id, body, created.Version);

        Assert.NotEqual(created.Version, changed.Version);
        Assert.Equal(
            [(developer.Id, 2_600m, EngagementBody.FirstDay), (tester.Id, 12_000m, EngagementBody.FirstDay)],
            changed.Rates.Select(rate => (rate.DesignationId, rate.Amount, rate.EffectiveFrom)));
        await ClientsApi.AssertProblemAsync(stale, HttpStatusCode.Conflict, "concurrency.conflict");
        EngagementsApi.AssertSame(changed, await EngagementsApi.ReadAsync(client, clientId, created.Id));
    }

    [Fact]
    public async Task Change_Milestones_KeepsTheIdsOfTheOnesItNames()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var person = await PersonAsync(client, "Anita Rao");
        var body = EngagementBody.InMilestones(
            person.Id,
            new MilestoneBody(Id: null, "Design approved", 75_000m, EngagementBody.FirstDay.AddDays(40)),
            new MilestoneBody(Id: null, "Site live", 175_000m, EngagementBody.LastDay));
        var created = await EngagementsApi.CreateAsync(client, clientId, body);
        var live = created.Milestones[1];

        var changed = await EngagementsApi.ChangeAsync(client, clientId, created, body with
        {
            Milestones =
            [
                new MilestoneBody(live.Id, "Site live and handed over", 200_000m, EngagementBody.LastDay.AddDays(10)),
                new MilestoneBody(Id: null, "First pages", 50_000m, EngagementBody.FirstDay.AddDays(60)),
            ],
        });

        Assert.Equal(
            [("First pages", 50_000m), ("Site live and handed over", 200_000m)],
            changed.Milestones.Select(milestone => (milestone.Name, milestone.Amount)));
        Assert.Equal((live.Id, EngagementBody.LastDay.AddDays(10)), (changed.Milestones[1].Id, changed.Milestones[1].ExpectedOn));
        Assert.DoesNotContain(created.Milestones[0].Id, changed.Milestones.Select(milestone => milestone.Id));
    }

    [Fact]
    public async Task Change_NamingAMilestoneSomebodyRemovedSinceItWasRead_Returns409ForTheContractAndChangesNothing()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var person = await PersonAsync(client, "Anita Rao");
        var body = EngagementBody.InMilestones(person.Id, new MilestoneBody(Id: null, "Site live", 175_000m, EngagementBody.LastDay));
        var created = await EngagementsApi.CreateAsync(client, clientId, body);
        var changed = await EngagementsApi.ChangeAsync(client, clientId, created, EngagementBody.FixedPrice(person.Id));

        using var stale = await EngagementsApi.PutAsync(
            client,
            clientId,
            created.Id,
            body with { Name = "Website and app", Milestones = [new MilestoneBody(created.Milestones[0].Id, "Site live", 175_000m, EngagementBody.LastDay)] },
            created.Version);

        await ClientsApi.AssertProblemAsync(stale, HttpStatusCode.Conflict, "concurrency.conflict");
        EngagementsApi.AssertSame(changed, await EngagementsApi.ReadAsync(client, clientId, created.Id));
    }

    [Fact]
    public async Task Change_NamingAMilestoneOfAnotherContract_Returns400KeyedByItsIdAndChangesNothing()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var person = await PersonAsync(client, "Anita Rao");
        var body = EngagementBody.InMilestones(person.Id, new MilestoneBody(Id: null, "Site live", 175_000m, EngagementBody.LastDay));
        var created = await EngagementsApi.CreateAsync(client, clientId, body);
        var other = await EngagementsApi.CreateAsync(client, clientId, body);

        using var response = await EngagementsApi.PutAsync(
            client,
            clientId,
            created.Id,
            body with { Name = "Taken over", Milestones = [new MilestoneBody(other.Milestones[0].Id, "Taken over", 1m, EngagementBody.LastDay)] },
            created.Version);

        await ClientsApi.AssertInvalidAsync(response, "engagement.milestone-unknown", "milestones[0].id");
        EngagementsApi.AssertSame(created, await EngagementsApi.ReadAsync(client, clientId, created.Id));
        EngagementsApi.AssertSame(other, await EngagementsApi.ReadAsync(client, clientId, other.Id));
    }

    [Fact]
    public async Task Change_ToAnotherWayOfBillingAndBack_LeavesNothingOfTheOneBefore()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var person = await PersonAsync(client, "Anita Rao");
        var designation = await CompanyApi.AddDesignationAsync(client, "Developer");
        var byTime = EngagementBody.TimeWorked(person.Id, new RateBody(designation.Id, "hour", 2_500m, EngagementBody.FirstDay));
        var created = await EngagementsApi.CreateAsync(client, clientId, byTime);

        var priced = await EngagementsApi.ChangeAsync(client, clientId, created, EngagementBody.FixedPrice(person.Id));
        var again = await EngagementsApi.ChangeAsync(client, clientId, priced, byTime);

        Assert.Equal((EngagementBilling.FixedPrice, 250_000m), (priced.Billing, priced.Amount));
        Assert.Empty(priced.Rates);
        Assert.Equal((EngagementBilling.TimeWorked, null), (again.Billing, again.Amount));
        Assert.Equal(designation.Id, Assert.Single(again.Rates).DesignationId);
    }

    [Fact]
    public async Task Change_ContractOfSomebodyWhoLeftForADesignationDeletedSince_IsSaved()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var left = await PersonAsync(client, "Anita Rao");
        var designation = await CompanyApi.AddDesignationAsync(client, "Developer");
        var rate = new RateBody(designation.Id, "hour", 2_500m, EngagementBody.FirstDay);
        var body = EngagementBody.TimeWorked(left.Id, rate);
        var created = await EngagementsApi.CreateAsync(client, clientId, body);
        await CompanyApi.DeactivateAsync(client, left);
        await CompanyApi.DeleteDesignationAsync(client, designation);

        var changed = await EngagementsApi.ChangeAsync(client, clientId, created, body with { Name = "Handed over", Rates = [rate, rate with { Amount = 2_600m, EffectiveFrom = EngagementBody.LastDay }] });

        Assert.Equal(("Handed over", "Anita Rao", false), (changed.Name, changed.ResponsibleName, changed.ResponsibleActive));
        Assert.Equal([(designation.Name, 2_500m), (designation.Name, 2_600m)], changed.Rates.Select(one => (one.DesignationName, one.Amount)));
    }

    [Fact]
    public async Task Change_ToAPersonWhoIsNotActive_Returns400KeyedByResponsibleId()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var created = await EngagementsApi.CreateAsync(client, clientId, EngagementBody.FixedPrice((await PersonAsync(client, "Anita Rao")).Id));
        var left = await PersonAsync(client, "Rahul Shah");
        await CompanyApi.DeactivateAsync(client, left);

        using var response = await EngagementsApi.PutAsync(client, clientId, created.Id, EngagementBody.FixedPrice(left.Id), created.Version);

        await ClientsApi.AssertInvalidAsync(response, "engagement.responsible-not-active", "responsibleId");
    }

    [Fact]
    public async Task Change_ToARateOfADesignationTheCompanyDoesNotHave_Returns400KeyedByTheDesignationAndChangesNothing()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var person = await PersonAsync(client, "Anita Rao");
        var known = new RateBody((await CompanyApi.AddDesignationAsync(client, "Developer")).Id, "hour", 2_500m, EngagementBody.FirstDay);
        var deleted = await CompanyApi.AddDesignationAsync(client, "Tester");
        await CompanyApi.DeleteDesignationAsync(client, deleted);
        var created = await EngagementsApi.CreateAsync(client, clientId, EngagementBody.TimeWorked(person.Id, known));

        foreach (var id in new[] { deleted.Id, Guid.CreateVersion7() })
        {
            using var response = await EngagementsApi.PutAsync(client, clientId, created.Id, EngagementBody.TimeWorked(person.Id, known, known with { DesignationId = id }), created.Version);

            await ClientsApi.AssertInvalidAsync(response, "engagement.designation-unknown", "rates[1].designationId");
        }

        EngagementsApi.AssertSame(created, await EngagementsApi.ReadAsync(client, clientId, created.Id));
    }

    [Fact]
    public async Task Change_WithAVersionTheApiNeverIssued_Returns400KeyedByVersion()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var body = EngagementBody.FixedPrice((await PersonAsync(client, "Anita Rao")).Id);
        var created = await EngagementsApi.CreateAsync(client, clientId, body);

        using var response = await EngagementsApi.PutAsync(client, clientId, created.Id, body, "not a version");

        await ClientsApi.AssertInvalidAsync(response, "engagement.version-invalid", "version");
    }

    [Fact]
    public async Task EveryUseCase_OfAContractOfAnotherClientOrADeletedOne_Returns404NotFound()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var otherClientId = await ContactsApi.ClientAsync(client);
        var body = EngagementBody.FixedPrice((await PersonAsync(client, "Anita Rao")).Id);
        var kept = await EngagementsApi.CreateAsync(client, clientId, body);
        var gone = await EngagementsApi.CreateAsync(client, clientId, body);
        using (var deleted = await EngagementsApi.DeleteAsync(client, clientId, gone.Id))
        {
            Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        }

        foreach (var (owner, engagement) in new[] { (otherClientId, kept), (clientId, gone) })
        {
            using var found = await EngagementsApi.GetAsync(client, owner, engagement.Id);
            using var changed = await EngagementsApi.PutAsync(client, owner, engagement.Id, body, engagement.Version);
            using var deleted = await EngagementsApi.DeleteAsync(client, owner, engagement.Id);

            await ClientsApi.AssertProblemAsync(found, HttpStatusCode.NotFound, "engagement.not-found");
            await ClientsApi.AssertProblemAsync(changed, HttpStatusCode.NotFound, "engagement.not-found");
            await ClientsApi.AssertProblemAsync(deleted, HttpStatusCode.NotFound, "engagement.not-found");
        }

        Assert.Equal(kept.Id, Assert.Single((await EngagementsApi.ListAsync(client, clientId)).Items).Id);
        EngagementsApi.AssertSame(kept, await EngagementsApi.ReadAsync(client, clientId, kept.Id));
    }

    [Fact]
    public async Task EveryUseCase_OfADeletedClient_Returns404ClientNotFound()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var body = EngagementBody.FixedPrice((await PersonAsync(client, "Anita Rao")).Id);
        var created = await EngagementsApi.CreateAsync(client, clientId, body);
        using (var deleted = await ClientsApi.DeleteAsync(client, clientId))
        {
            Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        }

        using var listed = await client.GetAsync(EngagementsApi.Path(clientId), TestContext.Current.CancellationToken);
        using var found = await EngagementsApi.GetAsync(client, clientId, created.Id);
        using var added = await EngagementsApi.PostAsync(client, clientId, body);
        using var changed = await EngagementsApi.PutAsync(client, clientId, created.Id, body, created.Version);
        using var removed = await EngagementsApi.DeleteAsync(client, clientId, created.Id);

        foreach (var response in new[] { listed, found, added, changed, removed })
        {
            await ClientsApi.AssertProblemAsync(response, HttpStatusCode.NotFound, "client.not-found");
        }
    }

    private static Task<RegisteredPerson> PersonAsync(HttpClient administrator, string name) => CompanyApi.RegisterPersonAsync(administrator, name, CompanyApi.UniqueWorkEmail());

    private HttpClient Administrator() => factory.CreateClient().AsUser(TestUsers.Administrator);
}

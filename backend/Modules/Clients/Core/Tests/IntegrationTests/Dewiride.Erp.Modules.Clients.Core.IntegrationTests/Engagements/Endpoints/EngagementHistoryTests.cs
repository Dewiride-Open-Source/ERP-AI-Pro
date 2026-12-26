using System.Net;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Contacts.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Shared;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Engagements.Endpoints;

// The history of a contract is what the audit trail files under it: its own changes and those of its rates and milestones.
public sealed class EngagementHistoryTests(ErpApiFactory factory) : IClassFixture<ErpApiFactory>
{
    [Fact]
    public async Task History_OfAContractAddedAndChanged_ShowsItByItsNameWithOnlyWhatChanged()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var anita = await PersonAsync(client, "Anita Rao");
        var rahul = await PersonAsync(client, "Rahul Shah");
        var body = EngagementBody.FixedPrice(anita.Id) with { ReminderDays = 30 };
        var created = await EngagementsApi.CreateAsync(client, clientId, body);

        await EngagementsApi.ChangeAsync(client, clientId, created, body with { Amount = 260_000m, EndsOn = null, ResponsibleId = rahul.Id });

        var history = await ClientsApi.ChangesOfAsync(client, created.Id);
        Assert.Equal([ChangeOperation.Created, ChangeOperation.Updated], history.Select(change => change.Operation));
        Assert.All(history, change => Assert.Equal((EngagementsApi.ChangeKey, created.Id, "Website rebuild", EngagementsApi.ChangeKey), (change.EntityType, change.EntityId, change.EntityName, change.SubjectType)));
        Assert.Contains(new RecordedValue("amount.amount", ChangeValueKind.Number, Before: null, "250000"), history[0].Changes);
        Assert.Equal(
            [
                new RecordedValue("amount.amount", ChangeValueKind.Number, "250000", "260000"),
                new RecordedValue("endsOn", ChangeValueKind.Date, $"{EngagementBody.LastDay:yyyy-MM-dd}", After: null),
                new RecordedValue("responsibleId", ChangeValueKind.Reference, anita.Id.ToString(), rahul.Id.ToString(), "identity.users.people", "Anita Rao", "Rahul Shah"),
            ],
            history[1].Changes.OrderBy(value => value.Property, StringComparer.Ordinal));
    }

    [Fact]
    public async Task History_OfAContractWithoutAnAmountOfItsOwn_RecordsItAsMissingAndNotAsZero()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var person = await PersonAsync(client, "Anita Rao");
        var created = await EngagementsApi.CreateAsync(client, clientId, EngagementBody.InMilestones(person.Id, new MilestoneBody(Id: null, "Site live", 175_000m, EngagementBody.LastDay)));

        var priced = await EngagementsApi.ChangeAsync(client, clientId, created, EngagementBody.FixedPrice(person.Id));
        await EngagementsApi.ChangeAsync(client, clientId, priced, EngagementBody.InMilestones(person.Id, new MilestoneBody(Id: null, "Site live", 175_000m, EngagementBody.LastDay)));

        var ofTheContract = (await ClientsApi.ChangesOfAsync(client, created.Id)).Where(change => change.EntityType == EngagementsApi.ChangeKey).ToList();
        Assert.Equal(3, ofTheContract.Count);
        Assert.Equal([(null, null), (null, null)], AmountsOf(ofTheContract[0]));
        Assert.Equal([(null, "250000"), (null, "INR")], AmountsOf(ofTheContract[1]));
        Assert.Equal([("250000", null), ("INR", null)], AmountsOf(ofTheContract[2]));
    }

    [Fact]
    public async Task History_OfRates_FilesThemUnderTheContractByDesignationAndDayAndRecordsNothingOfTheContractItself()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var person = await PersonAsync(client, "Anita Rao");
        var developer = await CompanyApi.AddDesignationAsync(client, "Developer");
        var kept = new RateBody(developer.Id, "hour", 2_500m, EngagementBody.FirstDay);
        var dropped = new RateBody(developer.Id, "day", 18_000m, EngagementBody.LastDay);
        var body = EngagementBody.TimeWorked(person.Id, kept, dropped);
        var created = await EngagementsApi.CreateAsync(client, clientId, body);
        var before = await ClientsApi.ChangesOfAsync(client, created.Id);

        await EngagementsApi.ChangeAsync(client, clientId, created, body with { Rates = [kept with { Amount = 2_600m }] });

        var after = (await ClientsApi.ChangesOfAsync(client, created.Id)).Skip(before.Count).ToList();
        Assert.Equal(3, before.Count);
        Assert.Equal([EngagementsApi.RateChangeKey, EngagementsApi.RateChangeKey, EngagementsApi.ChangeKey], before.Select(change => change.EntityType).Order(StringComparer.Ordinal));
        Assert.All(after, change => Assert.Equal((EngagementsApi.RateChangeKey, EngagementsApi.ChangeKey, "Website rebuild"), (change.EntityType, change.SubjectType, change.SubjectName)));
        Assert.Equal([ChangeOperation.Updated, ChangeOperation.Deleted], after.Select(change => change.Operation).Order());
        var repriced = after.Single(change => change.Operation == ChangeOperation.Updated);
        Assert.Equal($"{developer.Name} from {EngagementBody.FirstDay:dd-MM-yyyy}", repriced.EntityName);
        Assert.Equal(new RecordedValue("amount.amount", ChangeValueKind.Number, "2500", "2600"), Assert.Single(repriced.Changes));
        var removed = after.Single(change => change.Operation == ChangeOperation.Deleted);
        Assert.Null(removed.EntityName);
        Assert.Contains(removed.Changes, value => (value.Property, value.Before, value.After, value.BeforeName) == ("designationId", developer.Id.ToString(), null, developer.Name));
        Assert.Contains(removed.Changes, value => (value.Property, value.Before, value.After) == ("effectiveFrom", $"{EngagementBody.LastDay:yyyy-MM-dd}", null));
    }

    [Fact]
    public async Task History_OfAMilestone_FilesItUnderTheContractByItsName()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var person = await PersonAsync(client, "Anita Rao");
        var body = EngagementBody.InMilestones(person.Id, new MilestoneBody(Id: null, "Site live", 175_000m, EngagementBody.LastDay));
        var created = await EngagementsApi.CreateAsync(client, clientId, body);
        var milestone = Assert.Single(created.Milestones);

        await EngagementsApi.ChangeAsync(client, clientId, created, body with { Milestones = [new MilestoneBody(milestone.Id, "Site handed over", 175_000m, EngagementBody.LastDay)] });

        var renamed = (await ClientsApi.ChangesOfAsync(client, created.Id))[^1];
        Assert.Equal((EngagementsApi.MilestoneChangeKey, milestone.Id, "Site handed over"), (renamed.EntityType, renamed.EntityId, renamed.EntityName));
        Assert.Equal(new RecordedValue("name", ChangeValueKind.Text, "Site live", "Site handed over"), Assert.Single(renamed.Changes));
    }

    [Fact]
    public async Task History_OfADeletedContract_KeepsItsName()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var created = await EngagementsApi.CreateAsync(client, clientId, EngagementBody.FixedPrice((await PersonAsync(client, "Anita Rao")).Id));

        using var deleted = await EngagementsApi.DeleteAsync(client, clientId, created.Id);

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        var history = await ClientsApi.ChangesOfAsync(client, created.Id);
        Assert.Equal([ChangeOperation.Created, ChangeOperation.Deleted], history.Select(change => change.Operation));
        Assert.All(history, change => Assert.Equal("Website rebuild", change.EntityName));
    }

    private static IEnumerable<(string? Before, string? After)> AmountsOf(RecordedChange change) =>
        change.Changes
            .Where(value => value.Property.StartsWith("amount", StringComparison.Ordinal))
            .OrderBy(value => value.Property, StringComparer.Ordinal)
            .Select(value => (value.Before, value.After));

    private static Task<RegisteredPerson> PersonAsync(HttpClient administrator, string name) => CompanyApi.RegisterPersonAsync(administrator, name, CompanyApi.UniqueWorkEmail());

    private HttpClient Administrator() => factory.CreateClient().AsUser(TestUsers.Administrator);
}

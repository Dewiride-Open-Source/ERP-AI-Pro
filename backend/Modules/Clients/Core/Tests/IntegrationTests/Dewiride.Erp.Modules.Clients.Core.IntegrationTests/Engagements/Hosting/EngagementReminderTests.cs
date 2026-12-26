using System.Net;
using Dewiride.Erp.BuildingBlocks.Application.Actors;
using Dewiride.Erp.BuildingBlocks.Email;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Endpoints.Paging;
using Dewiride.Erp.BuildingBlocks.Jobs.Domain;
using Dewiride.Erp.BuildingBlocks.Jobs.Queue;
using Dewiride.Erp.BuildingBlocks.Kernel.Access;
using Dewiride.Erp.BuildingBlocks.Kernel.Time;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Application.Reminding;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Endpoints.Responses;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Hosting;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Contacts.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Engagements.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Shared;
using Dewiride.Erp.Modules.Identity.Users.Contracts.People;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;
using Dewiride.Erp.Testing.Email;
using Dewiride.Erp.Testing.Graph;
using Dewiride.Erp.Testing.Jobs;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Engagements.Hosting;

// A reminder looks at all the contracts in the database, which the tests of the project share, so every test has a year of its own and
// finds the emails about its own contract by the name of that contract.
public sealed class EngagementReminderTests(ClientsHost host) : IClassFixture<ClientsHost>
{
    [Fact]
    public async Task Remind_FromTheDayTheContractNamesUntilItsLastDay_EmailsThePersonResponsibleOnce()
    {
        using var administrator = host.Administrator();
        var client = await ClientsApi.CreateAsync(administrator, ClientBody.Unregistered());
        var person = await CompanyApi.RegisterPersonAsync(administrator, "Anita Rao", CompanyApi.UniqueWorkEmail(), "manager");
        var body = Ending(new DateOnly(2031, 3, 31), person) with { OrderNumber = "PO-15", OrderDate = new DateOnly(2030, 4, 2) };
        var engagement = await EngagementsApi.CreateAsync(administrator, client.Id, body);
        var firstDay = IndianStandardTime.StartOfIstDay(new DateOnly(2031, 3, 1));

        await RemindAsync(host.Factory, firstDay.AddSeconds(-1));
        Assert.Empty(await EmailsAboutAsync(administrator, engagement));
        foreach (var moment in new[] { firstDay, firstDay.AddDays(1), IndianStandardTime.StartOfIstDay(new DateOnly(2031, 4, 1)).AddSeconds(-1) })
        {
            await RemindAsync(host.Factory, moment);
        }

        var email = Assert.Single(await EmailsAboutAsync(administrator, engagement));
        Assert.Equal($"{engagement.Name} for {client.LegalName} ends on 31 March 2031", email.Subject);
        Assert.Equal(new EmailRecipient("Anita Rao", person.WorkEmail), Assert.Single(email.Recipients));
        var text = await TextOfAsync(email);
        Assert.Contains("PO-15 of 2 April 2030", text, StringComparison.Ordinal);
        Assert.Contains("because you are responsible for this contract", text, StringComparison.Ordinal);
        Assert.Contains($"/clients/core/clients/{client.Id}/engagements/{engagement.Id}\"", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Remind_ContractRecordedOnItsLastDay_StillEmails()
    {
        using var administrator = host.Administrator();
        var lastDay = new DateOnly(2032, 3, 31);
        var engagement = await AgreeAsync(administrator, Ending(lastDay, await PersonAsync(administrator, "Anita Rao")));

        await RemindAsync(host.Factory, Morning(lastDay));

        Assert.Single(await EmailsAboutAsync(administrator, engagement));
    }

    [Fact]
    public async Task Remind_AfterTheContractIsHandedOverAndItsLastDayMoves_EmailsWhoeverIsResponsibleThen()
    {
        using var administrator = host.Administrator();
        var clientId = await ContactsApi.ClientAsync(administrator);
        var (first, second) = (await PersonAsync(administrator, "Anita Rao"), await PersonAsync(administrator, "Rahul Shah"));
        var body = Ending(new DateOnly(2033, 6, 30), first);
        var engagement = await EngagementsApi.CreateAsync(administrator, clientId, body);
        await RemindAsync(host.Factory, Morning(new DateOnly(2033, 6, 1)));

        engagement = await EngagementsApi.ChangeAsync(administrator, clientId, engagement, body with { ResponsibleId = second.Id });
        await RemindAsync(host.Factory, Morning(new DateOnly(2033, 6, 2)));
        Assert.Equal([first.WorkEmail, second.WorkEmail], (await EmailsAboutAsync(administrator, engagement)).Select(AddressOf));

        await EngagementsApi.ChangeAsync(administrator, clientId, engagement, body with { ResponsibleId = second.Id, EndsOn = new DateOnly(2033, 9, 30) });
        await RemindAsync(host.Factory, Morning(new DateOnly(2033, 6, 3)));
        Assert.Equal(2, (await EmailsAboutAsync(administrator, engagement)).Count);
        await RemindAsync(host.Factory, Morning(new DateOnly(2033, 9, 1)));

        var emails = await EmailsAboutAsync(administrator, engagement);
        Assert.Equal([first.WorkEmail, second.WorkEmail, second.WorkEmail], emails.Select(AddressOf));
        Assert.EndsWith("ends on 30 September 2033", emails[^1].Subject, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Remind_ContractWithoutAnEndOrAReminderAndOneEndedOrDeleted_EmailsNobody()
    {
        using var administrator = host.Administrator();
        var person = await PersonAsync(administrator, "Anita Rao");
        var body = Ending(new DateOnly(2034, 5, 20), person);
        var withoutEnd = await AgreeAsync(administrator, body with { Name = ClientBody.UniqueName("Without an end"), EndsOn = null });
        var withoutReminder = await AgreeAsync(administrator, body with { Name = ClientBody.UniqueName("Without a reminder"), ReminderDays = null });
        var ended = await AgreeAsync(administrator, body with { Name = ClientBody.UniqueName("Ended"), EndsOn = new DateOnly(2034, 5, 9) });
        var clientId = await ContactsApi.ClientAsync(administrator);
        var deleted = await EngagementsApi.CreateAsync(administrator, clientId, body with { Name = ClientBody.UniqueName("Deleted") });
        using var noContract = await EngagementsApi.DeleteAsync(administrator, clientId, deleted.Id);
        var clientToDelete = await ContactsApi.ClientAsync(administrator);
        var ofDeletedClient = await EngagementsApi.CreateAsync(administrator, clientToDelete, body with { Name = ClientBody.UniqueName("Of a deleted client") });
        using var noClient = await ClientsApi.DeleteAsync(administrator, clientToDelete);
        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.NoContent), (noContract.StatusCode, noClient.StatusCode));

        await RemindAsync(host.Factory, Morning(new DateOnly(2034, 5, 10)));

        foreach (var engagement in new[] { withoutEnd, withoutReminder, ended, deleted, ofDeletedClient })
        {
            Assert.Empty(await EmailsAboutAsync(administrator, engagement));
        }
    }

    [Fact]
    public async Task Remind_PersonWhoCannotSignInAnyMore_EmailsTheAdministratorsInTheirPlace()
    {
        using var administrator = host.Administrator();
        var substitute = new TestUser(Guid.CreateVersion7(), "Vikram Iyer", CompanyApi.UniqueWorkEmail(), [AppRoles.User, AppRoles.Administrator]);
        using var signedIn = await host.SignInAsync(substitute);
        var person = await PersonAsync(administrator, "Anita Rao");
        var engagement = await AgreeAsync(administrator, Ending(new DateOnly(2035, 1, 31), person));
        await CompanyApi.DeactivateAsync(administrator, person);

        await RemindAsync(host.Factory, Morning(new DateOnly(2035, 1, 15)));

        var emails = await EmailsAboutAsync(administrator, engagement);
        Assert.DoesNotContain(person.WorkEmail, emails.Select(AddressOf));
        var text = await TextOfAsync(Assert.Single(emails, email => AddressOf(email) == substitute.UserName));
        Assert.Contains("Anita Rao, who is responsible for this contract, cannot sign in to the ERP.", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Remind_PersonWhoCannotSignInAnyMoreWithoutAnAdministratorToWriteTo_LogsTheContract()
    {
        using var administrator = host.Administrator();
        var person = await PersonAsync(administrator, "Anita Rao");
        var engagement = await AgreeAsync(administrator, Ending(new DateOnly(2038, 1, 31), person));
        await CompanyApi.DeactivateAsync(administrator, person);
        var logger = new FakeLogger<EngagementReminders>();
        await using var scope = host.Factory.Services.CreateAsyncScope();
        var reminders = ActivatorUtilities.CreateInstance<EngagementReminders>(scope.ServiceProvider, new FakeTimeProvider(Morning(new DateOnly(2038, 1, 15))), new NobodyToWriteTo(), logger);

        await reminders.RemindAsync(TestContext.Current.CancellationToken);

        Assert.Empty(await EmailsAboutAsync(administrator, engagement));
        var logged = Assert.Single(logger.Collector.GetSnapshot());
        Assert.Equal(LogLevel.Warning, logged.Level);
        Assert.Contains(engagement.Id.ToString(), logged.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Remind_PersonWhoMayNotSeeClients_NamesTheContractWithoutALinkToIt()
    {
        using var administrator = host.Administrator();
        var engagement = await AgreeAsync(administrator, Ending(new DateOnly(2036, 1, 31), await PersonAsync(administrator, "Anita Rao")));

        await RemindAsync(host.Factory, Morning(new DateOnly(2036, 1, 15)));

        var text = await TextOfAsync(Assert.Single(await EmailsAboutAsync(administrator, engagement)));
        Assert.Contains(engagement.Name, text, StringComparison.Ordinal);
        Assert.DoesNotContain(engagement.Id.ToString(), text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Remind_WhileTheErpSendsNoEmailsOrTheModuleIsOff_EmailsNobodyUntilBothAllowIt()
    {
        using var administrator = host.Administrator();
        var engagement = await AgreeAsync(administrator, Ending(new DateOnly(2037, 1, 31), await PersonAsync(administrator, "Anita Rao")));
        var morning = Morning(new DateOnly(2037, 1, 15));
        await using var withoutEmails = new ErpApiFactory().WithConfiguration(ErpApiFactory.EmailDeliveryKey, nameof(EmailDelivery.None));
        await using var withoutClients = new ErpApiFactory().WithFeature(CoreModule.FeatureFlag, enabled: false);

        await RemindAsync(withoutEmails, morning);
        await RemindAsync(withoutClients, morning);
        Assert.Empty(await EmailsAboutAsync(administrator, engagement));
        await RemindAsync(host.Factory, morning.AddDays(1));

        Assert.Single(await EmailsAboutAsync(administrator, engagement));
    }

    [Fact]
    public async Task Run_OfTheJob_EmailsAboutContractsThatEndSoon()
    {
        using var administrator = host.Administrator();
        var lastDay = IndianStandardTime.Today(TimeProvider.System).AddDays(3);
        var engagement = await AgreeAsync(administrator, Ending(lastDay, await PersonAsync(administrator, "Anita Rao")));
        await using var scope = host.Factory.Services.CreateAsyncScope();
        var run = await scope.ServiceProvider.GetRequiredService<IJobQueue>().EnqueueAsync<EngagementReminderJob>($"test:{Guid.CreateVersion7()}", TestContext.Current.CancellationToken);

        var outcome = await new JobRunnerDriver(host.Factory.Services).RunAsync(run, TestContext.Current.CancellationToken);

        Assert.Equal(JobRunStatus.Succeeded, outcome.Status);
        Assert.Single(await EmailsAboutAsync(administrator, engagement));
    }

    private static EngagementBody Ending(DateOnly lastDay, RegisteredPerson responsible) =>
        EngagementBody.FixedPrice(responsible.Id) with { Name = ClientBody.UniqueName("Website rebuild"), EndsOn = lastDay, ReminderDays = 30 };

    private static async Task<EngagementResponse> AgreeAsync(HttpClient administrator, EngagementBody body) =>
        await EngagementsApi.CreateAsync(administrator, await ContactsApi.ClientAsync(administrator), body);

    private static Task<RegisteredPerson> PersonAsync(HttpClient administrator, string name) => CompanyApi.RegisterPersonAsync(administrator, name, CompanyApi.UniqueWorkEmail());

    private static DateTimeOffset Morning(DateOnly day) => IndianStandardTime.StartOfIstDay(day).AddHours(9);

    private static async Task RemindAsync(ErpApiFactory factory, DateTimeOffset now)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await ActivatorUtilities.CreateInstance<EngagementReminders>(scope.ServiceProvider, new FakeTimeProvider(now)).RemindAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<IReadOnlyList<QueuedEmail>> EmailsAboutAsync(HttpClient administrator, EngagementResponse engagement)
    {
        var path = new Uri($"/api/platform/email/messages?sort=queuedAt:asc&filter={ClientsApi.Filter($"text:contains:{engagement.Name}")}", UriKind.Relative);
        using var response = await administrator.GetAsync(path, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return (await ClientsApi.ReadAsync<PagedResponse<QueuedEmail>>(response)).Items;
    }

    private static string AddressOf(QueuedEmail email) => Assert.Single(email.Recipients).Address;

    private async Task<string> TextOfAsync(QueuedEmail email)
    {
        await new EmailDriver(host.Factory.Services).SendAsync(EmailMessageId.From(email.Id), TestContext.Current.CancellationToken);
        var address = AddressOf(email);

        return host.Factory.Services.GetRequiredService<TestMailbox>().Sent.Single(sent => sent.Subject == email.Subject && sent.Recipients.Any(recipient => recipient.Address == address)).Html;
    }

    private sealed record QueuedEmail(Guid Id, string Subject, IReadOnlyList<EmailRecipient> Recipients);

    private sealed class NobodyToWriteTo : IPeopleContacts
    {
        public Task<IReadOnlyList<PersonContact>> ContactsOfAsync(IReadOnlyCollection<Guid> objectIds, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<PersonContact>>([]);

        public Task<IReadOnlyList<PersonContact>> HoldersOfAsync(ErpRole role, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<PersonContact>>([]);
    }
}

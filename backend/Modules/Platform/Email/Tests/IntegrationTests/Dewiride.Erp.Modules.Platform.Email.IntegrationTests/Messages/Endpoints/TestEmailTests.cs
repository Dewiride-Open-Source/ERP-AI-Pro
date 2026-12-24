using System.Net;
using Dewiride.Erp.BuildingBlocks.Email;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Log;
using Dewiride.Erp.BuildingBlocks.Idempotency.Http;
using Dewiride.Erp.BuildingBlocks.Jobs.Domain;
using Dewiride.Erp.Modules.Platform.Email.Messages.Application.Commands.SendTestEmail;
using Dewiride.Erp.Modules.Platform.Email.Messages.Endpoints.Responses;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;
using Dewiride.Erp.Testing.Graph;

namespace Dewiride.Erp.Modules.Platform.Email.IntegrationTests.Messages.Endpoints;

public sealed class TestEmailTests(EmailHost host) : IClassFixture<EmailHost>
{
    [Fact]
    public async Task SendTest_AsAnAdministrator_SendsThemATestEmailTheWayEveryEmailGoes()
    {
        var (client, person) = await host.SignInAdministratorAsync();
        using var session = client;

        using var response = await EmailApi.SendTestAsync(client, NewKey());

        var email = await EmailApi.ReadAsync<EmailResponse>(response, HttpStatusCode.OK);
        Assert.Equal((SendTestEmailHandler.Kind, $"Test email from {TestMailbox.Name}", EmailState.Waiting), (email.Kind, email.Subject, email.State));
        Assert.Equal([new EmailRecipientResponse(person.Name, person.Address)], email.Recipients);
        Assert.Equal(JobRunStatus.Succeeded, await host.SendAsync(EmailMessageId.From(email.Id)));
        var sent = Assert.Single(host.Mailbox.Sent, sent => sent.Recipients.Contains(person));
        Assert.Equal(email.Subject, sent.Subject);
        Assert.Contains("This is a test email", sent.Html, StringComparison.Ordinal);
        Assert.Contains("Emails from the ERP reach you.", sent.Html, StringComparison.Ordinal);
        Assert.Equal(EmailState.Sent, Assert.Single((await EmailApi.ListAsync(client, person)).Items).State);
    }

    [Fact]
    public async Task SendTest_RepeatedUnderTheSameKey_AnswersTheSameEmailAndSendsNoSecondOne()
    {
        var (client, person) = await host.SignInAdministratorAsync();
        using var session = client;
        var key = NewKey();

        using var first = await EmailApi.SendTestAsync(client, key);
        using var repeated = await EmailApi.SendTestAsync(client, key);
        using var another = await EmailApi.SendTestAsync(client, NewKey());

        var firstId = (await EmailApi.ReadAsync<EmailResponse>(first, HttpStatusCode.OK)).Id;
        Assert.Equal(firstId, (await EmailApi.ReadAsync<EmailResponse>(repeated, HttpStatusCode.OK)).Id);
        Assert.NotEqual(firstId, (await EmailApi.ReadAsync<EmailResponse>(another, HttpStatusCode.OK)).Id);
        Assert.Equal(2, (await EmailApi.ListAsync(client, person)).TotalCount);
    }

    [Fact]
    public async Task SendTest_WithoutAnIdempotencyKey_AnswersBadRequest()
    {
        using var client = host.Administrator();

        using var response = await client.PostAsync(EmailApi.TestsPath, content: null, TestContext.Current.CancellationToken);

        await EmailApi.AssertProblemAsync(response, HttpStatusCode.BadRequest, IdempotencyProblems.KeyMissing);
    }

    [Fact]
    public async Task SendTest_CallerWithoutARecord_AnswersThatNobodyCanReceiveIt()
    {
        using var client = host.Administrator();

        using var response = await EmailApi.SendTestAsync(client, NewKey());

        await EmailApi.AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, EmailErrors.RecipientInvalid.Code);
    }

    [Fact]
    public async Task SendTest_ErpNotSetUpToSendEmails_SaysSo()
    {
        await using var factory = new ErpApiFactory().WithConfiguration(ErpApiFactory.EmailDeliveryKey, nameof(EmailDelivery.None));
        using var client = factory.CreateClient().AsUser(TestUsers.Administrator);

        using var response = await EmailApi.SendTestAsync(client, NewKey());

        await EmailApi.AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, EmailErrors.NotSetUp.Code);
    }

    private static string NewKey() => Guid.CreateVersion7().ToString();
}

using System.Net;
using Dewiride.Erp.BuildingBlocks.Email;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Log;
using Dewiride.Erp.BuildingBlocks.Jobs.Domain;
using Dewiride.Erp.Modules.Platform.Email.Messages.Endpoints.Responses;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;
using Dewiride.Erp.Testing.Graph;

namespace Dewiride.Erp.Modules.Platform.Email.IntegrationTests.Messages.Endpoints;

public sealed class SendAgainTests(EmailHost host) : IClassFixture<EmailHost>
{
    [Fact]
    public async Task SendAgain_EmailThatCouldNotBeSent_WaitsAtOnceAndIsThenSent()
    {
        var recipient = EmailHost.NewRecipient();
        host.Mailbox.Refuse(recipient.Address, HttpStatusCode.BadRequest, "ErrorInvalidRecipients");
        var id = await host.QueueAsync(recipient);
        Assert.Equal(JobRunStatus.DeadLettered, await host.SendAsync(id));
        host.Mailbox.TakeAgain(recipient.Address);
        using var client = host.Administrator();

        using var response = await EmailApi.SendAgainAsync(client, id.Value);

        var email = await EmailApi.ReadAsync<EmailResponse>(response, HttpStatusCode.OK);
        Assert.Equal((id.Value, EmailState.Waiting, (DateTimeOffset?)null), (email.Id, email.State, email.NextTryAt));
        Assert.Equal(JobRunStatus.Succeeded, await host.SendAsync(id));
        Assert.Single(host.Mailbox.Sent, sent => sent.Recipients.Contains(recipient));
        Assert.Equal(EmailState.Sent, Assert.Single((await EmailApi.ListAsync(client, recipient)).Items).State);
    }

    [Fact]
    public async Task SendAgain_EmailWaitingForItsNextTry_IsDueAtOnce()
    {
        var recipient = EmailHost.NewRecipient();
        host.Mailbox.Refuse(recipient.Address, HttpStatusCode.Forbidden, TestMailbox.AccessDeniedCode);
        var id = await host.QueueAsync(recipient);
        Assert.Equal(JobRunStatus.Failed, await host.SendAsync(id));
        host.Mailbox.TakeAgain(recipient.Address);
        using var client = host.Administrator();

        using var response = await EmailApi.SendAgainAsync(client, id.Value);

        var email = await EmailApi.ReadAsync<EmailResponse>(response, HttpStatusCode.OK);
        Assert.Equal((EmailState.Waiting, (DateTimeOffset?)null), (email.State, email.NextTryAt));
        Assert.Equal(JobRunStatus.Succeeded, await host.SendAsync(id));
    }

    [Fact]
    public async Task SendAgain_EmailThatWasSentOrWaitsForItsFirstTry_AnswersConflict()
    {
        var recipient = EmailHost.NewRecipient();
        var sent = await host.QueueAsync(recipient);
        await host.SendAsync(sent);
        var untried = await host.QueueAsync(recipient);
        using var client = host.Administrator();

        using var again = await EmailApi.SendAgainAsync(client, sent.Value);
        using var early = await EmailApi.SendAgainAsync(client, untried.Value);

        await EmailApi.AssertProblemAsync(again, HttpStatusCode.Conflict, EmailErrors.NotResendable.Code);
        await EmailApi.AssertProblemAsync(early, HttpStatusCode.Conflict, EmailErrors.NotResendable.Code);
    }

    [Fact]
    public async Task SendAgain_ErpNotSetUpToSendEmails_SaysSo()
    {
        var recipient = EmailHost.NewRecipient();
        host.Mailbox.Refuse(recipient.Address, HttpStatusCode.BadRequest, "ErrorInvalidRecipients");
        var id = await host.QueueAsync(recipient);
        await host.SendAsync(id);
        await using var factory = new ErpApiFactory().WithConfiguration(ErpApiFactory.EmailDeliveryKey, nameof(EmailDelivery.None));
        using var client = factory.CreateClient().AsUser(TestUsers.Administrator);

        using var response = await EmailApi.SendAgainAsync(client, id.Value);

        await EmailApi.AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, EmailErrors.NotSetUp.Code);
    }

    [Fact]
    public async Task SendAgain_UnknownEmail_AnswersNotFound()
    {
        using var client = host.Administrator();

        using var response = await EmailApi.SendAgainAsync(client, Guid.CreateVersion7());

        await EmailApi.AssertProblemAsync(response, HttpStatusCode.NotFound, EmailErrors.NotFound.Code);
    }
}

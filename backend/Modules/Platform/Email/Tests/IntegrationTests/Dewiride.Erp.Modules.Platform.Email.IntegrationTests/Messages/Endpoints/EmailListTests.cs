using System.Net;
using System.Text.Json;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Log;
using Dewiride.Erp.BuildingBlocks.Jobs.Domain;
using Dewiride.Erp.Modules.Platform.Email.Messages.Endpoints.Responses;
using Dewiride.Erp.Testing.Graph;

namespace Dewiride.Erp.Modules.Platform.Email.IntegrationTests.Messages.Endpoints;

public sealed class EmailListTests(EmailHost host) : IClassFixture<EmailHost>
{
    [Fact]
    public async Task List_EmailsInEveryState_AnswersTheNewestFirstWithWhereEachStandsAndWhy()
    {
        var recipient = EmailHost.NewRecipient();
        var sent = await host.QueueAsync(recipient, "Sent");
        Assert.Equal(JobRunStatus.Succeeded, await host.SendAsync(sent));
        var failed = await host.QueueAsync(recipient, "Failed");
        host.Mailbox.Refuse(recipient.Address, HttpStatusCode.BadRequest, "ErrorInvalidRecipients");
        Assert.Equal(JobRunStatus.DeadLettered, await host.SendAsync(failed));
        var retried = await host.QueueAsync(recipient, "Tried once");
        host.Mailbox.Refuse(recipient.Address, HttpStatusCode.Forbidden, TestMailbox.AccessDeniedCode);
        Assert.Equal(JobRunStatus.Failed, await host.SendAsync(retried));
        var untried = await host.QueueAsync(recipient, "Not tried yet");
        using var client = host.Administrator();

        var page = await EmailApi.ListAsync(client, recipient);

        Assert.Equal(4, page.TotalCount);
        Assert.Equal([untried.Value, retried.Value, failed.Value, sent.Value], page.Items.Select(email => email.Id));
        Assert.Equal([EmailState.Waiting, EmailState.Waiting, EmailState.Failed, EmailState.Sent], page.Items.Select(email => email.State));
        Assert.Equal([null, EmailErrors.SenderRefused.Code, EmailErrors.Rejected.Code, null], page.Items.Select(email => email.ProblemCode));
        Assert.Equal([null, EmailErrors.SenderRefused.Message, EmailErrors.Rejected.Message, null], page.Items.Select(email => email.ProblemMessage));
        Assert.Equal([false, true, false, false], page.Items.Select(email => email.NextTryAt is not null));
        Assert.Equal([false, false, false, true], page.Items.Select(email => email.SentAt is not null));
        Assert.All(page.Items, email => Assert.Equal(("test.emails.sample", new EmailRecipientResponse(recipient.Name, recipient.Address)), (email.Kind, Assert.Single(email.Recipients))));
    }

    [Fact]
    public async Task List_AnyEmail_AnswersItInThisShapeWithoutItsText()
    {
        var recipient = EmailHost.NewRecipient();
        await host.QueueAsync(recipient, "With a file", await host.UploadAsync());
        using var client = host.Administrator();

        using var response = await client.GetAsync(EmailApi.MessagesPath($"?filter={Uri.EscapeDataString($"text:contains:{recipient.Address}")}"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var body = JsonDocument.Parse(content);
        var email = Assert.Single(body.RootElement.GetProperty("items").EnumerateArray());
        Assert.Equal(
            ["id", "kind", "recipients", "subject", "attachmentCount", "queuedAt", "state", "sentAt", "nextTryAt", "problemCode", "problemMessage"],
            email.EnumerateObject().Select(member => member.Name));
        Assert.Equal(("With a file", 1, "waiting"), (email.GetProperty("subject").GetString(), email.GetProperty("attachmentCount").GetInt32(), email.GetProperty("state").GetString()));
        Assert.DoesNotContain(EmailHost.Text, content, StringComparison.Ordinal);
    }

    [Fact]
    public async Task List_PagedSortedAndFiltered_AnswersThatPartOfTheEmails()
    {
        var recipient = EmailHost.NewRecipient();
        var sent = await host.QueueAsync(recipient, "First");
        await host.SendAsync(sent);
        var second = await host.QueueAsync(recipient, "Second");
        var third = await host.QueueAsync(recipient, "Third");
        using var client = host.Administrator();

        var notSent = await EmailApi.ListAsync(client, recipient, ";sent:in:false", "&sort=queuedAt:asc&page=2&pageSize=1");
        var alreadySent = await EmailApi.ListAsync(client, recipient, ";sent:in:true");
        var bySubject = await EmailApi.ListAsync(client, recipient, ";text:contains:SECOND");

        Assert.Equal((2, 1, 2), (notSent.Page, notSent.PageSize, notSent.TotalCount));
        Assert.Equal([third.Value], notSent.Items.Select(email => email.Id));
        Assert.Equal([sent.Value], alreadySent.Items.Select(email => email.Id));
        Assert.Equal([second.Value], bySubject.Items.Select(email => email.Id));
    }

    [Theory]
    [InlineData("?sort=subject:asc", QueryErrors.InvalidField)]
    [InlineData("?filter=html:contains:salary", QueryErrors.InvalidField)]
    [InlineData("?filter=sent:eq:perhaps", QueryErrors.InvalidValue)]
    public async Task List_SortOrFilterTheListDoesNotOffer_AnswersBadRequest(string query, string code)
    {
        using var client = host.Administrator();

        using var response = await client.GetAsync(EmailApi.MessagesPath(query), TestContext.Current.CancellationToken);

        await EmailApi.AssertProblemAsync(response, HttpStatusCode.BadRequest, code);
    }
}

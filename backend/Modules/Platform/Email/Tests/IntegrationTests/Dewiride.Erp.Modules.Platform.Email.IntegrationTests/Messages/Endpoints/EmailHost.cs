using System.Text;
using Dewiride.Erp.BuildingBlocks.Application.Actors;
using Dewiride.Erp.BuildingBlocks.Attachments.Domain;
using Dewiride.Erp.BuildingBlocks.Attachments.Service;
using Dewiride.Erp.BuildingBlocks.Email.Content;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Queueing;
using Dewiride.Erp.BuildingBlocks.Jobs.Domain;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;
using Dewiride.Erp.Testing.Email;
using Dewiride.Erp.Testing.Graph;

namespace Dewiride.Erp.Modules.Platform.Email.IntegrationTests.Messages.Endpoints;

// A request signed in by the test header runs no admission, so its persona has no record with a work email; a test that sends its
// caller an email signs an administrator of its own in, whose sign-in leaves that record. The host runs no job loop, so an email
// waits until a test sends it.
public sealed class EmailHost : IAsyncDisposable
{
    public const string Text = "Please look at the salary register.";

    public ErpApiFactory Factory { get; } = new ErpApiFactory().WithTestEndpoints(TestSignIn.Map);

    public TestMailbox Mailbox => Factory.Services.GetRequiredService<TestMailbox>();

    public static EmailRecipient NewRecipient() => new("Asha Rao", $"recipient.{Guid.CreateVersion7():N}@example.com");

    public HttpClient Administrator() => Factory.CreateClient().AsUser(TestUsers.Administrator);

    public async Task<(HttpClient Client, EmailRecipient Person)> SignInAdministratorAsync()
    {
        var objectId = Guid.CreateVersion7();
        var user = new TestUser(objectId, "Meera Nair", $"administrator.{objectId:N}@example.com", [AppRoles.User, AppRoles.Administrator]);
        Factory.Services.GetRequiredService<TestTokenEndpoint>().Admit(user);
        var client = TestSignIn.CreateClient(Factory);
        using var signIn = await TestSignIn.SignInAsync(client, user);

        return (client, new EmailRecipient(user.Name, user.UserName));
    }

    public async Task<EmailMessageId> QueueAsync(EmailRecipient recipient, string subject = "A sample needs you", params AttachmentId[] attachments)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var draft = new EmailDraft("test.emails.sample", $"api:{Guid.CreateVersion7()}", [recipient], subject, new EmailContent("Samples", subject, [new EmailParagraph(Text)])) { Attachments = attachments };
        var queued = await scope.ServiceProvider.GetRequiredService<IEmails>().QueueAsync(draft, TestContext.Current.CancellationToken);
        Assert.True(queued.IsSuccess, queued.Error?.Message);

        return queued.Value;
    }

    public async Task<AttachmentId> UploadAsync()
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        using var content = new MemoryStream(Encoding.UTF8.GetBytes("The terms of the sample."), writable: false);
        var uploaded = await scope.ServiceProvider.GetRequiredService<IAttachmentService>().UploadAsync(new AttachmentUpload("terms.txt", "text/plain", content, Record: null), TestContext.Current.CancellationToken);
        Assert.True(uploaded.IsSuccess, uploaded.Error?.Message);

        return uploaded.Value.Id;
    }

    public async Task<JobRunStatus> SendAsync(EmailMessageId id) => (await new EmailDriver(Factory.Services).SendAsync(id, TestContext.Current.CancellationToken)).Status;

    public ValueTask DisposeAsync() => Factory.DisposeAsync();
}

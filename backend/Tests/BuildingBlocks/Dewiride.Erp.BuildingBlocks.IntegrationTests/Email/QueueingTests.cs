using Dewiride.Erp.BuildingBlocks.Attachments.Domain;
using Dewiride.Erp.BuildingBlocks.Email;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Queueing;
using Dewiride.Erp.BuildingBlocks.IntegrationTests.Attachments;
using Dewiride.Erp.BuildingBlocks.IntegrationTests.Email.Fakes;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Email;

[Collection(EmailHolders.Name)]
public sealed class QueueingTests
{
    [Fact]
    public async Task QueueAsync_CallerWithoutAChange_SavesTheEmail()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var draft = EmailsDatabase.Draft();

        var queued = await emails.QueueAsync(draft);

        Assert.Equal(queued.Value, Assert.Single(await emails.EmailsOfAsync(draft.Key)).Id);
    }

    [Fact]
    public async Task QueueAsync_SameKindAndKeyAgain_AnswersTheEmailAlreadyQueued()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var draft = EmailsDatabase.Draft();
        var first = await emails.QueueAsync(draft);

        var second = await emails.QueueAsync(draft with { Key = draft.Key.ToUpperInvariant() });

        Assert.Equal(first.Value, second.Value);
        Assert.Single(await emails.EmailsOfAsync(draft.Key));
    }

    [Fact]
    public async Task QueueAsync_SameKeyOfAnotherKind_IsAnotherEmail()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var draft = EmailsDatabase.Draft();
        var first = await emails.QueueAsync(draft);

        var second = await emails.QueueAsync(draft with { Kind = "test.emails.other" });

        Assert.NotEqual(first.Value, second.Value);
    }

    [Fact]
    public async Task QueueAsync_SameKindAndKeySavedElsewhereMeanwhile_AnswersThatEmail()
    {
        await using var emails = await EmailsDatabase.CreateAsync(configure: EmailSaveHook.Register);
        var draft = EmailsDatabase.Draft();
        EmailMessageId? elsewhere = null;
        emails.Services.GetRequiredService<EmailSaveHook>().BeforeNextSave(async () => elsewhere = (await emails.QueueAsync(draft)).Value);

        var queued = await emails.QueueAsync(draft);

        Assert.Equal(elsewhere, queued.Value);
        Assert.Single(await emails.EmailsOfAsync(draft.Key));
    }

    [Fact]
    public async Task QueueAsync_EmailsNotSetUp_RefusesAndSavesNothing()
    {
        await using var emails = await EmailsDatabase.CreateAsync(EmailDelivery.None);
        var draft = EmailsDatabase.Draft();
        await using var scope = emails.Services.CreateAsyncScope();

        var refused = await emails.QueueAsync(draft);

        Assert.False(scope.ServiceProvider.GetRequiredService<IEmails>().IsSetUp);
        Assert.Equal(EmailErrors.NotSetUp, refused.Error);
        Assert.Empty(await emails.EmailsOfAsync(draft.Key));
    }

    [Fact]
    public async Task QueueAsync_OneRecipientWithoutAnAddress_RefusesTheWholeEmail()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var draft = EmailsDatabase.Draft() with { Recipients = [EmailsDatabase.Asha, new EmailRecipient("Ravi Menon", "ravi")] };

        var refused = await emails.QueueAsync(draft);

        Assert.Equal(EmailErrors.RecipientInvalid, refused.Error);
        Assert.Empty(await emails.EmailsOfAsync(draft.Key));
    }

    [Fact]
    public async Task QueueAsync_AttachmentThatIsGone_Refuses()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var deleted = await emails.UploadAsync("invoice.pdf", TestFiles.PdfType, TestFiles.Pdf(64));
        await emails.DeleteFileAsync(deleted);

        Assert.Equal(EmailErrors.AttachmentMissing, (await emails.QueueAsync(EmailsDatabase.Draft() with { Attachments = [deleted] })).Error);
        Assert.Equal(EmailErrors.AttachmentMissing, (await emails.QueueAsync(EmailsDatabase.Draft() with { Attachments = [AttachmentId.Create()] })).Error);
    }

    [Fact]
    public async Task QueueAsync_AttachmentsOfTheMostBytesTogether_AreTakenAndOneByteMoreIsNot()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        const int half = (int)(EmailDraft.MaxAttachmentBytes / 2);
        var first = await emails.UploadAsync("first.pdf", TestFiles.PdfType, TestFiles.Pdf(half));
        var second = await emails.UploadAsync("second.pdf", TestFiles.PdfType, TestFiles.Pdf(half));
        var larger = await emails.UploadAsync("larger.pdf", TestFiles.PdfType, TestFiles.Pdf(half + 1));

        var taken = await emails.QueueAsync(EmailsDatabase.Draft() with { Attachments = [first, second] });
        var refused = await emails.QueueAsync(EmailsDatabase.Draft() with { Attachments = [first, larger] });

        Assert.Equal([first, second], (await emails.EmailAsync(taken.Value)).Attachments);
        Assert.Equal(EmailErrors.AttachmentsTooLarge, refused.Error);
    }
}

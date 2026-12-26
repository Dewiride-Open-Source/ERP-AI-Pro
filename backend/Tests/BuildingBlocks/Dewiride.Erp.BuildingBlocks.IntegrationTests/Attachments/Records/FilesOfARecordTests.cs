using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;
using Dewiride.Erp.BuildingBlocks.Attachments.Domain;
using Dewiride.Erp.BuildingBlocks.Attachments.Records;
using Dewiride.Erp.BuildingBlocks.Attachments.Service;
using Dewiride.Erp.BuildingBlocks.Auditing.Changes;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.Testing;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Attachments.Records;

public sealed class FilesOfARecordTests(ErpApiFactory factory) : IClassFixture<ErpApiFactory>
{
    private const string PapersKey = "test.records.papers";

    private const string LettersKey = "test.records.letters";

    [Fact]
    public async Task ListAsync_FilesOfSeveralRecords_AnswersThoseOfTheRecordAskedForAlone()
    {
        var stamp = TestFiles.Stamp();
        var paper = new OwningRecord(PapersKey, Guid.CreateVersion7());
        var otherPaper = new OwningRecord(PapersKey, Guid.CreateVersion7());
        var letterOfTheSameId = new OwningRecord(LettersKey, paper.Id);
        await UploadAsync(stamp, "first-of-the-paper", paper);
        await UploadAsync(stamp, "second-of-the-paper", paper);
        await UploadAsync(stamp, "of-another-paper", otherPaper);
        await UploadAsync(stamp, "of-a-letter", letterOfTheSameId);
        await UploadAsync(stamp, "of-no-record", record: null);

        Assert.Equal([$"{stamp}-second-of-the-paper.txt", $"{stamp}-first-of-the-paper.txt"], await NamesOfAsync(stamp, paper));
        Assert.Equal([$"{stamp}-of-another-paper.txt"], await NamesOfAsync(stamp, otherPaper));
        Assert.Equal([$"{stamp}-of-a-letter.txt"], await NamesOfAsync(stamp, letterOfTheSameId));
        Assert.Equal([$"{stamp}-of-no-record.txt"], await NamesOfAsync(stamp, record: null));
    }

    [Fact]
    public async Task GetAsync_FileOfARecord_SaysWhichRecordItBelongsTo()
    {
        var paper = new OwningRecord(PapersKey, Guid.CreateVersion7());
        var uploaded = await UploadAsync(TestFiles.Stamp(), "agreement", paper);

        var read = await UseServiceAsync(service => service.GetAsync(uploaded.Id, TestContext.Current.CancellationToken));

        Assert.Equal(paper, uploaded.Record);
        Assert.Equal(uploaded, read.Value);
    }

    [Fact]
    public async Task DeleteAsync_FileOfAnotherRecordOrOfNone_IsNotFoundAndTheFileStays()
    {
        var paper = new OwningRecord(PapersKey, Guid.CreateVersion7());
        var uploaded = await UploadAsync(TestFiles.Stamp(), "agreement", paper);

        foreach (var other in new[] { null, new OwningRecord(PapersKey, Guid.CreateVersion7()), new OwningRecord(LettersKey, paper.Id) })
        {
            var refused = await UseServiceAsync(service => service.DeleteAsync(uploaded.Id, other, TestContext.Current.CancellationToken));

            Assert.Equal(AttachmentErrors.NotFound, refused.Error);
        }

        Assert.True((await UseServiceAsync(service => service.GetAsync(uploaded.Id, TestContext.Current.CancellationToken))).IsSuccess);
        Assert.True((await UseServiceAsync(service => service.DeleteAsync(uploaded.Id, paper, TestContext.Current.CancellationToken))).IsSuccess);
        Assert.Equal(AttachmentErrors.NotFound, (await UseServiceAsync(service => service.GetAsync(uploaded.Id, TestContext.Current.CancellationToken))).Error);
    }

    [Fact]
    public async Task CreateDownloadLinkAsync_OnlyThroughItsOwnRecord_OpensTheFile()
    {
        var stamp = TestFiles.Stamp();
        var paper = new OwningRecord(PapersKey, Guid.CreateVersion7());
        var uploaded = await UploadAsync(stamp, "agreement", paper);

        var ofNoRecord = await UseServiceAsync(service => service.CreateDownloadLinkAsync(uploaded.Id, record: null, TestContext.Current.CancellationToken));
        var ofAnother = await UseServiceAsync(service => service.CreateDownloadLinkAsync(uploaded.Id, new OwningRecord(PapersKey, Guid.CreateVersion7()), TestContext.Current.CancellationToken));
        var link = await UseServiceAsync(service => service.CreateDownloadLinkAsync(uploaded.Id, paper, TestContext.Current.CancellationToken));

        Assert.Equal(AttachmentErrors.NotFound, ofNoRecord.Error);
        Assert.Equal(AttachmentErrors.NotFound, ofAnother.Error);
        var opened = await UseServiceAsync(service => service.OpenDownloadAsync(uploaded.Id, link.Value.Token, TestContext.Current.CancellationToken));
        await using var download = opened.Value;
        Assert.Equal($"{stamp}-agreement.txt", download.FileName);
    }

    [Fact]
    public async Task UploadAndDelete_FileOfARecord_AreFiledUnderTheRecordAndNamedByTheFile()
    {
        var stamp = TestFiles.Stamp();
        var paper = new OwningRecord(PapersKey, Guid.CreateVersion7());
        var uploaded = await UploadAsync(stamp, "agreement", paper);
        Assert.True((await UseServiceAsync(service => service.DeleteAsync(uploaded.Id, paper, TestContext.Current.CancellationToken))).IsSuccess);

        await using var scope = factory.Services.CreateAsyncScope();
        var history = await scope.ServiceProvider.GetRequiredService<IChangeHistory>()
            .ListAsync(ListRequest.Parse(null, null, null, $"subjectId:eq:{paper.Id}").Value, TestContext.Current.CancellationToken);

        Assert.Equal([ChangeOperation.Deleted, ChangeOperation.Created], history.Value.Items.Select(change => change.Operation));
        Assert.All(history.Value.Items, change =>
        {
            Assert.Equal(("platform.attachments.files", uploaded.Id.Value, PapersKey, paper.Id), (change.EntityType, change.EntityId, change.SubjectType, change.SubjectId));
            Assert.Equal($"{stamp}-agreement.txt", change.EntityName);
        });
        Assert.DoesNotContain(history.Value.Items[1].Changes, value => value.Property is "recordType" or "recordId");
    }

    private async Task<AttachmentDetails> UploadAsync(string stamp, string name, OwningRecord? record)
    {
        using var content = new MemoryStream(TestFiles.Text(stamp, 1_000), writable: false);
        var uploaded = await UseServiceAsync(service => service.UploadAsync(new AttachmentUpload($"{stamp}-{name}.txt", TestFiles.TextType, content, record), TestContext.Current.CancellationToken));

        return uploaded.Value;
    }

    private async Task<IEnumerable<string>> NamesOfAsync(string stamp, OwningRecord? record)
    {
        var listed = await UseServiceAsync(service => service.ListAsync(record, ListRequest.Parse(null, null, null, $"fileName:contains:{stamp}").Value, TestContext.Current.CancellationToken));

        return listed.Value.Items.Select(file => file.FileName);
    }

    private async Task<T> UseServiceAsync<T>(Func<IAttachmentService, Task<T>> call)
    {
        await using var scope = factory.Services.CreateAsyncScope();

        return await call(scope.ServiceProvider.GetRequiredService<IAttachmentService>());
    }
}

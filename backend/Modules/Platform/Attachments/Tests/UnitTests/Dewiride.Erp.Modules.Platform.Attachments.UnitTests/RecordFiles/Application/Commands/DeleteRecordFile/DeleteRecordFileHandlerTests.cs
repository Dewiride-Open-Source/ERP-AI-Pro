using Dewiride.Erp.BuildingBlocks.Attachments.Domain;
using Dewiride.Erp.BuildingBlocks.Attachments.Records;
using Dewiride.Erp.Modules.Platform.Attachments.RecordFiles.Application.Commands.DeleteRecordFile;
using Dewiride.Erp.Modules.Platform.Attachments.UnitTests.Files.Application;

namespace Dewiride.Erp.Modules.Platform.Attachments.UnitTests.RecordFiles.Application.Commands.DeleteRecordFile;

public sealed class DeleteRecordFileHandlerTests
{
    [Fact]
    public async Task HandleAsync_CallerWhoMayChangeTheRecord_DeletesTheFileOfThatRecord()
    {
        var service = new RecordingAttachmentService();
        var id = AttachmentId.Create();
        var handler = new DeleteRecordFileHandler(Access.With(RecordFileRights.Change), service);

        var deleted = await handler.HandleAsync(new DeleteRecordFileCommand(Access.Paper, id), TestContext.Current.CancellationToken);

        Assert.Equal(id, deleted.Value);
        Assert.Equal((id, Access.OwnerOfPaper), (service.ReceivedId, service.ReceivedRecord));
        Assert.Equal(TestContext.Current.CancellationToken, service.ReceivedCancellation);
    }

    [Fact]
    public async Task HandleAsync_CallerWhoMayOnlySeeTheRecord_DeletesNothing()
    {
        var service = new RecordingAttachmentService();
        var handler = new DeleteRecordFileHandler(Access.With(RecordFileRights.Read), service);

        var deleted = await handler.HandleAsync(new DeleteRecordFileCommand(Access.Paper, AttachmentId.Create()), TestContext.Current.CancellationToken);

        Assert.Equal(AttachmentErrors.RecordChangeForbidden, deleted.Error);
        Assert.Null(service.ReceivedId);
    }

    [Fact]
    public async Task HandleAsync_FileTheRecordDoesNotHave_ReturnsNotFound()
    {
        var service = new RecordingAttachmentService { Deletion = AttachmentErrors.NotFound };
        var handler = new DeleteRecordFileHandler(Access.With(RecordFileRights.Change), service);

        var deleted = await handler.HandleAsync(new DeleteRecordFileCommand(Access.Paper, AttachmentId.Create()), TestContext.Current.CancellationToken);

        Assert.Equal(AttachmentErrors.NotFound, deleted.Error);
    }
}

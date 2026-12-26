using Dewiride.Erp.BuildingBlocks.Attachments.Domain;
using Dewiride.Erp.BuildingBlocks.Attachments.Records;
using Dewiride.Erp.BuildingBlocks.Attachments.Service;
using Dewiride.Erp.Modules.Platform.Attachments.RecordFiles.Application.Commands.UploadRecordFile;
using Dewiride.Erp.Modules.Platform.Attachments.UnitTests.Files.Application;

namespace Dewiride.Erp.Modules.Platform.Attachments.UnitTests.RecordFiles.Application.Commands.UploadRecordFile;

public sealed class UploadRecordFileHandlerTests
{
    [Fact]
    public async Task HandleAsync_CallerWhoMayChangeTheRecord_StoresTheFileAsOneOfTheRecord()
    {
        var service = new RecordingAttachmentService();
        using var content = new MemoryStream([0x25, 0x50, 0x44, 0x46, 0x2D]);
        var handler = new UploadRecordFileHandler(Access.With(RecordFileRights.Change), service);

        var stored = await handler.HandleAsync(new UploadRecordFileCommand(Access.Paper, "agreement.pdf", "application/pdf", content), TestContext.Current.CancellationToken);

        Assert.Equal(RecordingAttachmentService.SampleDetails, stored.Value);
        Assert.Equal(new AttachmentUpload("agreement.pdf", "application/pdf", content, Access.OwnerOfPaper), service.ReceivedUpload);
        Assert.Equal(TestContext.Current.CancellationToken, service.ReceivedCancellation);
    }

    [Fact]
    public async Task HandleAsync_CallerWhoMayOnlySeeTheRecord_StoresNothing()
    {
        var service = new RecordingAttachmentService();
        using var content = new MemoryStream([0x25, 0x50, 0x44, 0x46, 0x2D]);
        var handler = new UploadRecordFileHandler(Access.With(RecordFileRights.Read), service);

        var stored = await handler.HandleAsync(new UploadRecordFileCommand(Access.Paper, "agreement.pdf", "application/pdf", content), TestContext.Current.CancellationToken);

        Assert.Equal(AttachmentErrors.RecordChangeForbidden, stored.Error);
        Assert.Null(service.ReceivedUpload);
    }
}

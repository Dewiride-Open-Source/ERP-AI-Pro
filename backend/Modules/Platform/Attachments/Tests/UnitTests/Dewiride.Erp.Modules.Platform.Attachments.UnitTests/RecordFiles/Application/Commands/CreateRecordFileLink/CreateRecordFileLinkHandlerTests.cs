using Dewiride.Erp.BuildingBlocks.Attachments.Domain;
using Dewiride.Erp.BuildingBlocks.Attachments.Records;
using Dewiride.Erp.Modules.Platform.Attachments.RecordFiles.Application.Commands.CreateRecordFileLink;
using Dewiride.Erp.Modules.Platform.Attachments.UnitTests.Files.Application;

namespace Dewiride.Erp.Modules.Platform.Attachments.UnitTests.RecordFiles.Application.Commands.CreateRecordFileLink;

public sealed class CreateRecordFileLinkHandlerTests
{
    [Fact]
    public async Task HandleAsync_CallerWhoMaySeeTheRecord_LinksToTheFileOfThatRecord()
    {
        var service = new RecordingAttachmentService();
        var id = AttachmentId.Create();
        var handler = new CreateRecordFileLinkHandler(Access.With(RecordFileRights.Read), service);

        var link = await handler.HandleAsync(new CreateRecordFileLinkCommand(Access.Paper, id), TestContext.Current.CancellationToken);

        Assert.Equal(service.Link.Value, link.Value);
        Assert.Equal((id, Access.OwnerOfPaper), (service.ReceivedId, service.ReceivedRecord));
        Assert.Equal(TestContext.Current.CancellationToken, service.ReceivedCancellation);
    }

    [Fact]
    public async Task HandleAsync_RecordTheCallerMayNotSee_LinksToNothing()
    {
        var service = new RecordingAttachmentService();
        var handler = new CreateRecordFileLinkHandler(Access.With(RecordFileRights.None), service);

        var link = await handler.HandleAsync(new CreateRecordFileLinkCommand(Access.Paper, AttachmentId.Create()), TestContext.Current.CancellationToken);

        Assert.Equal(AttachmentErrors.RecordNotFound, link.Error);
        Assert.Null(service.ReceivedId);
    }
}

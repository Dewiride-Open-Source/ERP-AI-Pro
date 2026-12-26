using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;
using Dewiride.Erp.BuildingBlocks.Attachments.Domain;
using Dewiride.Erp.BuildingBlocks.Attachments.Records;
using Dewiride.Erp.Modules.Platform.Attachments.RecordFiles.Application.Queries.ListRecordFiles;
using Dewiride.Erp.Modules.Platform.Attachments.UnitTests.Files.Application;

namespace Dewiride.Erp.Modules.Platform.Attachments.UnitTests.RecordFiles.Application.Queries.ListRecordFiles;

public sealed class ListRecordFilesHandlerTests
{
    [Fact]
    public async Task HandleAsync_CallerWhoMaySeeTheRecord_ListsTheFilesOfThatRecord()
    {
        var service = new RecordingAttachmentService();
        var request = ListRequest.Parse(2, 10, "fileName:asc", null).Value;
        var handler = new ListRecordFilesHandler(Access.With(RecordFileRights.Read), service);

        var page = await handler.HandleAsync(new ListRecordFilesQuery(Access.Paper, request), TestContext.Current.CancellationToken);

        Assert.Equal(RecordingAttachmentService.SampleDetails, Assert.Single(page.Value.Items));
        Assert.Same(request, service.ReceivedRequest);
        Assert.Equal(Access.OwnerOfPaper, service.ReceivedRecord);
        Assert.Equal(TestContext.Current.CancellationToken, service.ReceivedCancellation);
    }

    [Fact]
    public async Task HandleAsync_RecordTheCallerMayNotSee_ListsNothing()
    {
        var service = new RecordingAttachmentService();
        var handler = new ListRecordFilesHandler(Access.With(RecordFileRights.None), service);

        var page = await handler.HandleAsync(new ListRecordFilesQuery(Access.Paper, ListRequest.Default), TestContext.Current.CancellationToken);

        Assert.Equal(AttachmentErrors.RecordNotFound, page.Error);
        Assert.Null(service.ReceivedRequest);
    }
}

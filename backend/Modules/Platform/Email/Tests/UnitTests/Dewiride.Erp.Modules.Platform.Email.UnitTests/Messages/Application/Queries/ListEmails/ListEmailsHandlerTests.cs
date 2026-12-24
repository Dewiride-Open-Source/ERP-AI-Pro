using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;
using Dewiride.Erp.BuildingBlocks.Email.Log;
using Dewiride.Erp.Modules.Platform.Email.Messages.Application.Queries.ListEmails;

namespace Dewiride.Erp.Modules.Platform.Email.UnitTests.Messages.Application.Queries.ListEmails;

public sealed class ListEmailsHandlerTests
{
    [Fact]
    public async Task HandleAsync_Request_HandsItToTheLogAndReturnsItsPage()
    {
        var page = new PagedResult<EmailDetails>([EmailSamples.Email(EmailState.Failed)], 2, 10, 11);
        var log = new RecordingEmailLog { Emails = page };
        var request = ListRequest.Parse(2, 10, "sentAt:asc", "sent:eq:false").Value;

        var result = await new ListEmailsHandler(log).HandleAsync(new ListEmailsQuery(request), TestContext.Current.CancellationToken);

        Assert.Same(page, result.Value);
        Assert.Equal([nameof(IEmailLog.ListAsync)], log.Calls);
        Assert.Same(request, log.ReceivedRequest);
        Assert.Equal(TestContext.Current.CancellationToken, log.ReceivedCancellation);
    }

    [Fact]
    public async Task HandleAsync_RequestTheLogRefuses_ReturnsTheRefusal()
    {
        var refusal = QueryErrors.Field("html", ["queuedAt", "sentAt"]);
        var log = new RecordingEmailLog { Emails = refusal };

        var result = await new ListEmailsHandler(log).HandleAsync(new ListEmailsQuery(ListRequest.Default), TestContext.Current.CancellationToken);

        Assert.Equal(refusal, result.Error);
    }
}

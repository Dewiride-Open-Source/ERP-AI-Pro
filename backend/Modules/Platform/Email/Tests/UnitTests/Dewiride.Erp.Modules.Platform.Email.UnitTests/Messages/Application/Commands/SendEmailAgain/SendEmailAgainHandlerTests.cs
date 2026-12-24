using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Log;
using Dewiride.Erp.Modules.Platform.Email.Messages.Application.Commands.SendEmailAgain;

namespace Dewiride.Erp.Modules.Platform.Email.UnitTests.Messages.Application.Commands.SendEmailAgain;

public sealed class SendEmailAgainHandlerTests
{
    [Fact]
    public async Task HandleAsync_EmailThatCouldNotBeSent_ReturnsTheEmailAsTheLogPutItBack()
    {
        var waiting = EmailSamples.Email(EmailState.Waiting);
        var log = new RecordingEmailLog { SentAgain = waiting };

        var result = await new SendEmailAgainHandler(log).HandleAsync(new SendEmailAgainCommand(waiting.Id), TestContext.Current.CancellationToken);

        Assert.Same(waiting, result.Value);
        Assert.Equal([nameof(IEmailLog.SendAgainAsync)], log.Calls);
        Assert.Equal(waiting.Id, log.ReceivedId);
        Assert.Equal(TestContext.Current.CancellationToken, log.ReceivedCancellation);
    }

    [Fact]
    public async Task HandleAsync_EmailTheLogRefuses_ReturnsTheRefusal()
    {
        var log = new RecordingEmailLog { SentAgain = EmailErrors.NotResendable };

        var result = await new SendEmailAgainHandler(log).HandleAsync(new SendEmailAgainCommand(EmailMessageId.Create()), TestContext.Current.CancellationToken);

        Assert.Equal(EmailErrors.NotResendable, result.Error);
    }
}

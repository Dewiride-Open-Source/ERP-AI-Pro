using Dewiride.Erp.Modules.Platform.Email.Messages.Application.Queries.GetEmailDelivery;

namespace Dewiride.Erp.Modules.Platform.Email.UnitTests.Messages.Application.Queries.GetEmailDelivery;

public sealed class GetEmailDeliveryHandlerTests
{
    [Fact]
    public async Task HandleAsync_AnyDelivery_ReturnsWhatTheLogSays()
    {
        var log = new RecordingEmailLog();

        var result = await new GetEmailDeliveryHandler(log).HandleAsync(new GetEmailDeliveryQuery(), TestContext.Current.CancellationToken);

        Assert.Same(log.Delivery, result.Value);
    }
}

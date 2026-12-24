using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.BuildingBlocks.Email.Delivery;

// Hands one email to whatever delivers it. An answer of kind Unavailable means the same email may be taken later, so the sending
// job tries again; any other failure is final. Its message is shown to administrators, so it names no address and no text of the
// email.
public interface IEmailTransport
{
    EmailDelivery Delivery { get; }

    Task<Result> SendAsync(OutgoingEmail email, CancellationToken cancellationToken);
}

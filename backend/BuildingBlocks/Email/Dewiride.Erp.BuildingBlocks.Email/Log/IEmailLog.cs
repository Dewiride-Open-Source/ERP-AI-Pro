using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.BuildingBlocks.Email.Log;

// What an administrator sees and does with the emails of every module. The text of an email is never answered. The list sorts by
// queuedAt and sentAt, newest first unless asked otherwise, and filters by sent, queuedAt and text, which is looked for in the
// subject and in the names and addresses an email goes to.
public interface IEmailLog
{
    EmailDeliveryDetails GetDelivery();

    Task<Result<PagedResult<EmailDetails>>> ListAsync(ListRequest request, CancellationToken cancellationToken);

    Task<Result<EmailDetails>> GetAsync(EmailMessageId id, CancellationToken cancellationToken);

    Task<Result<EmailDetails>> SendAgainAsync(EmailMessageId id, CancellationToken cancellationToken);
}

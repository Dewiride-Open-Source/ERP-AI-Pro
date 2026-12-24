using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Email.Log;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.Modules.Platform.Email.Messages.Application.Queries.GetEmailDelivery;

internal sealed class GetEmailDeliveryHandler(IEmailLog log) : IQueryHandler<GetEmailDeliveryQuery, EmailDeliveryDetails>
{
    public Task<Result<EmailDeliveryDetails>> HandleAsync(GetEmailDeliveryQuery query, CancellationToken cancellationToken) =>
        Task.FromResult(Result.Success(log.GetDelivery()));
}

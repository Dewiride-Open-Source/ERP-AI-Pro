using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Email.Log;

namespace Dewiride.Erp.Modules.Platform.Email.Messages.Application.Queries.GetEmailDelivery;

internal sealed record GetEmailDeliveryQuery : IQuery<EmailDeliveryDetails>;

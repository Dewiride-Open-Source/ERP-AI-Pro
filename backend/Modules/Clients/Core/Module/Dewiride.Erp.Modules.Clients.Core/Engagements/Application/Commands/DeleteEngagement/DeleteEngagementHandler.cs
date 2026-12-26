using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Application.Commands.DeleteEngagement;

internal sealed class DeleteEngagementHandler(CoreDbContext context) : ICommandHandler<DeleteEngagementCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(DeleteEngagementCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var client = ClientId.From(command.ClientId);
        if (!await context.Clients.AnyAsync(c => c.Id == client, cancellationToken).ConfigureAwait(false))
        {
            return ClientErrors.NotFound;
        }

        var id = EngagementId.From(command.Id);
        var engagement = await context.Engagements.SingleOrDefaultAsync(e => e.ClientId == client && e.Id == id, cancellationToken).ConfigureAwait(false);
        if (engagement is null)
        {
            return EngagementErrors.NotFound;
        }

        context.Engagements.Remove(engagement);

        return engagement.Id.Value;
    }
}

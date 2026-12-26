using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Application.Commands.CreateEngagement;

internal sealed class CreateEngagementHandler(CoreDbContext context, EngagementTermsCheck check) : ICommandHandler<CreateEngagementCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(CreateEngagementCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var id = ClientId.From(command.ClientId);
        var client = await context.Clients
            .Where(c => c.Id == id)
            .Select(c => new { c.Currency })
            .SingleOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
        if (client is null)
        {
            return ClientErrors.NotFound;
        }

        var terms = await check.CheckAsync(command.Engagement.ToEntry(), client.Currency, changing: null, cancellationToken).ConfigureAwait(false);
        if (terms.IsFailure)
        {
            return terms.Error!;
        }

        var engagement = Engagement.Agree(id, terms.Value);
        if (engagement.IsFailure)
        {
            return engagement.Error!;
        }

        context.Engagements.Add(engagement.Value);

        return engagement.Value.Id.Value;
    }
}

using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application.Commands.DeleteClient;

internal sealed class DeleteClientHandler(CoreDbContext context) : ICommandHandler<DeleteClientCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(DeleteClientCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var id = ClientId.From(command.Id);
        var client = await context.Clients.SingleOrDefaultAsync(c => c.Id == id, cancellationToken).ConfigureAwait(false);
        if (client is null)
        {
            return ClientErrors.NotFound;
        }

        context.Clients.Remove(client);

        return client.Id.Value;
    }
}

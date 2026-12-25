using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Persistence.Versioning;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Clients;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application.Commands.ChangeClientStatus;

internal sealed class ChangeClientStatusHandler(CoreDbContext context) : ICommandHandler<ChangeClientStatusCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(ChangeClientStatusCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!RecordVersion.TryDecode(command.Version, out var version))
        {
            return ClientErrors.VersionInvalid;
        }

        var id = ClientId.From(command.Id);
        var client = await context.Clients.SingleOrDefaultAsync(c => c.Id == id, cancellationToken).ConfigureAwait(false);
        if (client is null)
        {
            return ClientErrors.NotFound;
        }

        context.Entry(client).Property(c => c.RowVersion).OriginalValue = version;
        if (command.Status == ClientStatus.Active)
        {
            client.MakeActive();
        }
        else
        {
            client.MakeInactive();
        }

        return client.Id.Value;
    }
}

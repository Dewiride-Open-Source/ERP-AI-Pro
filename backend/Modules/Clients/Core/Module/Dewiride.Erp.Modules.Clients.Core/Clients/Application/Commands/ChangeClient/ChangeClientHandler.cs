using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Persistence.Versioning;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application.Commands.ChangeClient;

// The version the edit was made from becomes the original rowversion, so saving refuses an edit of a client that changed since
// it was read.
internal sealed class ChangeClientHandler(CoreDbContext context, ClientProfiles profiles) : ICommandHandler<ChangeClientCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(ChangeClientCommand command, CancellationToken cancellationToken)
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

        var profile = await profiles.CheckAsync(command.Client.ToEntry(), id, cancellationToken).ConfigureAwait(false);
        if (profile.IsFailure)
        {
            return profile.Error!;
        }

        context.Entry(client).Property(c => c.RowVersion).OriginalValue = version;
        client.Describe(profile.Value);

        return client.Id.Value;
    }
}

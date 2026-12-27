using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Modules.Clients.Core.Persistence;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application.Commands.CreateClient;

internal sealed class CreateClientHandler(CoreDbContext context, ClientProfiles profiles) : ICommandHandler<CreateClientCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(CreateClientCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var profile = await profiles.CheckAsync(command.Client.Details.ToEntry(), changing: null, cancellationToken).ConfigureAwait(false);
        if (profile.IsFailure)
        {
            return profile.Error!;
        }

        var client = command.Client.Create(profile.Value);
        if (client.IsFailure)
        {
            return client.Error!;
        }

        context.Clients.Add(client.Value);

        return client.Value.Id.Value;
    }
}

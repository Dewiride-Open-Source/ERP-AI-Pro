using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Dewiride.Erp.Modules.Platform.ReferenceData.Contracts.Countries;
using Dewiride.Erp.Modules.Platform.ReferenceData.Contracts.IndianStates;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application.Queries.GetClient;

internal sealed class GetClientHandler(CoreDbContext context, IIndianStates states, ICountries countries) : IQueryHandler<GetClientQuery, ClientDetails>
{
    public async Task<Result<ClientDetails>> HandleAsync(GetClientQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var id = ClientId.From(query.Id);
        var client = await context.Clients.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id, cancellationToken).ConfigureAwait(false);
        if (client is null)
        {
            return ClientErrors.NotFound;
        }

        var names = await PlaceNames.ReadAsync(states, countries, cancellationToken).ConfigureAwait(false);

        return ClientDetails.From(client, names);
    }
}

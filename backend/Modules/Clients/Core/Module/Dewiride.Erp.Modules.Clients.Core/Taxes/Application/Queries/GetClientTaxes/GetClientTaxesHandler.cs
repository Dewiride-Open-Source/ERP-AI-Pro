using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Kernel.Time;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;
using Dewiride.Erp.Modules.Platform.ReferenceData.Contracts.IndianStates;

namespace Dewiride.Erp.Modules.Clients.Core.Taxes.Application.Queries.GetClientTaxes;

internal sealed class GetClientTaxesHandler(IClientTaxes clientTaxes, IIndianStates states, TimeProvider timeProvider) : IQueryHandler<GetClientTaxesQuery, ClientTaxesDetails>
{
    public async Task<Result<ClientTaxesDetails>> HandleAsync(GetClientTaxesQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var on = query.On ?? IndianStandardTime.Today(timeProvider);
        var taxes = await clientTaxes.FindAsync(query.ClientId, on, cancellationToken).ConfigureAwait(false);
        if (taxes is null)
        {
            return ClientErrors.NotFound;
        }

        var companyState = taxes.Gst is { } gst ? await states.FindAsync(gst.CompanyStateCode, on, cancellationToken).ConfigureAwait(false) : null;

        return new ClientTaxesDetails(on, taxes, companyState?.Name);
    }
}

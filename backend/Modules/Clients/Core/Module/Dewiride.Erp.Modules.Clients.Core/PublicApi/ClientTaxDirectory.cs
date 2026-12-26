using Dewiride.Erp.BuildingBlocks.Kernel.Time;
using Dewiride.Erp.Modules.Clients.Core.Clients.Application;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Dewiride.Erp.Modules.Clients.Core.Taxes.Application;
using Dewiride.Erp.Modules.Clients.Core.Taxes.Domain;
using Dewiride.Erp.Modules.Finance.Core.Contracts.GstRegistrations;
using Dewiride.Erp.Modules.Platform.ReferenceData.Contracts.IndianStates;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.PublicApi;

internal sealed class ClientTaxDirectory(CoreDbContext context, ICompanyGst company, IIndianStates states, StatutoryDeductions deductions) : IClientTaxes
{
    public async Task<ClientTaxes?> FindAsync(Guid clientId, DateOnly on, CancellationToken cancellationToken)
    {
        var id = ClientId.From(clientId);
        var client = await context.Clients
            .AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == id, cancellationToken)
            .ConfigureAwait(false);
        if (client is null)
        {
            return null;
        }

        var registration = await company.FindAsync(on, cancellationToken).ConfigureAwait(false);

        return new ClientTaxes(
            registration is null ? null : await GstOfAsync(client, registration, on, cancellationToken).ConfigureAwait(false),
            client.TaxDeduction is { } withheld
                ? await deductions.FindAsync(ClientTaxDeductions.ToTaxDeduction(withheld), on, CompanyStatus.IsIndividualOrFamily(registration), cancellationToken).ConfigureAwait(false)
                : null);
    }

    private async Task<ClientGst?> GstOfAsync(Client client, CompanyGst registration, DateOnly on, CancellationToken cancellationToken)
    {
        var territory = await states.FindAsync(registration.StateCode, on, cancellationToken).ConfigureAwait(false);
        if (territory is null)
        {
            return null;
        }

        var supplier = new Supplier(
            registration.StateCode,
            territory.Kind is IndianStateKind.UnionTerritory or IndianStateKind.OtherTerritory,
            registration.LetterOfUndertaking is not null);
        var charge = ServiceSupply.ChargeOn(client.Kind, client.StateCode, supplier);

        return new ClientGst(
            GstTreatments.ToTreatment(charge),
            registration.StateCode,
            FinancialYear.FromDate(on),
            charge == GstCharge.ZeroRated ? registration.LetterOfUndertaking : null,
            ServiceSupply.IsZeroRated(client.Kind) && charge != GstCharge.ZeroRated);
    }
}

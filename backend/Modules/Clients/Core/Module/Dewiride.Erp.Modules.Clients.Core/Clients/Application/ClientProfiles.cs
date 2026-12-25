using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Kernel.Time;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Dewiride.Erp.Modules.Platform.ReferenceData.Contracts.Countries;
using Dewiride.Erp.Modules.Platform.ReferenceData.Contracts.IndianStates;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application;

// What a client's own rules cannot see: that its State code stands for a State today, that its country is on the list and that
// no other client has its GSTIN.
internal sealed class ClientProfiles(CoreDbContext context, IIndianStates states, ICountries countries, TimeProvider timeProvider)
{
    public async Task<Result<ClientProfile>> CheckAsync(ClientEntry entry, ClientId? changing, CancellationToken cancellationToken)
    {
        var read = ClientProfile.From(entry);
        if (read.IsFailure)
        {
            return read;
        }

        var profile = read.Value;
        if (profile.StateCode is { } stateCode
            && await states.FindAsync(stateCode, IndianStandardTime.Today(timeProvider), cancellationToken).ConfigureAwait(false) is null)
        {
            return profile.Gstin is null ? ClientErrors.StateUnknown : ClientErrors.GstinStateUnknown;
        }

        if (await countries.FindAsync(profile.CountryCode, cancellationToken).ConfigureAwait(false) is null)
        {
            return ClientErrors.CountryUnknown;
        }

        if (profile.Gstin is { } gstin)
        {
            if (!await GstinLock.TryAcquireAsync(context, cancellationToken).ConfigureAwait(false))
            {
                return GstinLock.Busy;
            }

            var self = changing ?? default;
            var holder = await context.Clients
                .Where(c => c.Gstin == gstin && c.Id != self)
                .Select(c => c.LegalName)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);
            if (holder is not null)
            {
                return ClientErrors.GstinTaken(holder);
            }
        }

        return profile;
    }
}

using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Platform.ReferenceData.Contracts.Countries;
using Dewiride.Erp.Modules.Platform.ReferenceData.Contracts.IndianStates;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application;

// Where a client can be on one date: a State whose GST code is in force and a country on the list. Both are read once, whether
// one client is checked against them or the hundreds of an import.
internal sealed class KnownPlaces
{
    private readonly HashSet<string> _stateCodes;

    private readonly HashSet<string> _countryCodes;

    private KnownPlaces(HashSet<string> stateCodes, HashSet<string> countryCodes)
    {
        _stateCodes = stateCodes;
        _countryCodes = countryCodes;
    }

    public static async Task<KnownPlaces> ReadAsync(IIndianStates states, ICountries countries, DateOnly on, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(countries);

        var inForce = await states.ListAsync(on, cancellationToken).ConfigureAwait(false);
        var listed = await countries.ListAsync(cancellationToken).ConfigureAwait(false);

        return new KnownPlaces(
            inForce.Select(state => state.GstCode).ToHashSet(StringComparer.Ordinal),
            listed.Select(country => country.Code).ToHashSet(StringComparer.Ordinal));
    }

    // A client with a GSTIN has the State of its first two digits, so there it is the GSTIN that names no State.
    public Error? Refuse(ClientProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        if (profile.StateCode is { } stateCode && !_stateCodes.Contains(stateCode))
        {
            return profile.Gstin is null ? ClientErrors.StateUnknown : ClientErrors.GstinStateUnknown;
        }

        return _countryCodes.Contains(profile.CountryCode) ? null : ClientErrors.CountryUnknown;
    }
}

using Dewiride.Erp.Modules.Platform.ReferenceData.Contracts.Countries;
using Dewiride.Erp.Modules.Platform.ReferenceData.Contracts.IndianStates;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application;

// A GST State code can have stood for different territories over the years; the list holds the rows of a code oldest first, so
// the newest one names it.
internal sealed class PlaceNames
{
    private readonly Dictionary<string, string> _states = new(StringComparer.Ordinal);

    private readonly Dictionary<string, string> _countries = new(StringComparer.Ordinal);

    private PlaceNames()
    {
    }

    public static async Task<PlaceNames> ReadAsync(IIndianStates states, ICountries countries, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(countries);

        var names = new PlaceNames();
        foreach (var state in await states.ListAsync(on: null, cancellationToken).ConfigureAwait(false))
        {
            names._states[state.GstCode] = state.Name;
        }

        foreach (var country in await countries.ListAsync(cancellationToken).ConfigureAwait(false))
        {
            names._countries[country.Code] = country.Name;
        }

        return names;
    }

    public string? StateOf(string? stateCode) => stateCode is null ? null : _states.GetValueOrDefault(stateCode);

    public string? CountryOf(string countryCode) => _countries.GetValueOrDefault(countryCode);
}

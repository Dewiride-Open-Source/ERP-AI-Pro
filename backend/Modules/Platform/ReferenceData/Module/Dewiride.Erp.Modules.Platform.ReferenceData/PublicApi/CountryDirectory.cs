using Dewiride.Erp.Modules.Platform.ReferenceData.Contracts.Countries;
using Dewiride.Erp.Modules.Platform.ReferenceData.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Platform.ReferenceData.PublicApi;

internal sealed class CountryDirectory(ReferenceDataDbContext context) : ICountries
{
    public async Task<IReadOnlyList<CountryEntry>> ListAsync(CancellationToken cancellationToken) =>
        await context.Countries
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ThenBy(c => c.Code)
            .Select(c => new CountryEntry(c.Code, c.Name))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
}

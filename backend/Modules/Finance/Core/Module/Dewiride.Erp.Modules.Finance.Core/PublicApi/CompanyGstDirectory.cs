using Dewiride.Erp.BuildingBlocks.Kernel.Time;
using Dewiride.Erp.Modules.Finance.Core.Contracts.GstRegistrations;
using Dewiride.Erp.Modules.Finance.Core.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Finance.Core.PublicApi;

internal sealed class CompanyGstDirectory(CoreDbContext context) : ICompanyGst
{
    public async Task<CompanyGst?> FindAsync(DateOnly on, CancellationToken cancellationToken)
    {
        var registration = await context.GstRegistrations.AsNoTracking().SingleOrDefaultAsync(cancellationToken).ConfigureAwait(false);
        if (registration is null)
        {
            return null;
        }

        var year = FinancialYear.FromDate(on);
        var letter = await context.LettersOfUndertaking
            .AsNoTracking()
            .SingleOrDefaultAsync(l => l.FinancialYear == year, cancellationToken)
            .ConfigureAwait(false);

        return new CompanyGst(registration.Gstin, registration.StateCode, letter?.Number);
    }
}

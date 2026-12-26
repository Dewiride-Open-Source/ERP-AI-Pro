using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Kernel.Time;
using Dewiride.Erp.BuildingBlocks.Persistence.Versioning;
using Dewiride.Erp.Modules.Finance.Core.Persistence;
using Dewiride.Erp.Modules.Platform.ReferenceData.Contracts.IndianStates;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Application.Queries.GetGstRegistration;

internal sealed class GetGstRegistrationHandler(CoreDbContext context, IIndianStates states, TimeProvider timeProvider) : IQueryHandler<GetGstRegistrationQuery, GstRegistrationDetails>
{
    public async Task<Result<GstRegistrationDetails>> HandleAsync(GetGstRegistrationQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var today = IndianStandardTime.Today(timeProvider);
        var currentYear = FinancialYear.FromDate(today);
        var registration = await context.GstRegistrations.AsNoTracking().SingleOrDefaultAsync(cancellationToken).ConfigureAwait(false);
        if (registration is null)
        {
            return new GstRegistrationDetails(Gstin: null, StateCode: null, StateName: null, currentYear, [], Version: null);
        }

        var state = await states.FindAsync(registration.StateCode, today, cancellationToken).ConfigureAwait(false);
        var letters = await context.LettersOfUndertaking.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);

        return new GstRegistrationDetails(
            registration.Gstin,
            registration.StateCode,
            state?.Name,
            currentYear,
            [.. letters.OrderByDescending(letter => letter.FinancialYear).Select(LetterOfUndertakingDetails.From)],
            RecordVersion.Encode(registration.RowVersion));
    }
}

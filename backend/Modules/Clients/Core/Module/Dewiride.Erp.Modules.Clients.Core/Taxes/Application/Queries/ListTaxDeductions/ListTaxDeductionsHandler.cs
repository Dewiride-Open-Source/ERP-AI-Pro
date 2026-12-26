using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Kernel.Time;
using Dewiride.Erp.Modules.Finance.Core.Contracts.GstRegistrations;

namespace Dewiride.Erp.Modules.Clients.Core.Taxes.Application.Queries.ListTaxDeductions;

internal sealed class ListTaxDeductionsHandler(ICompanyGst company, StatutoryDeductions deductions, TimeProvider timeProvider) : IQueryHandler<ListTaxDeductionsQuery, TaxDeductionList>
{
    public async Task<Result<TaxDeductionList>> HandleAsync(ListTaxDeductionsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var on = query.On ?? IndianStandardTime.Today(timeProvider);
        var registration = await company.FindAsync(on, cancellationToken).ConfigureAwait(false);

        return new TaxDeductionList(on, await deductions.ListAsync(on, CompanyStatus.IsIndividualOrFamily(registration), cancellationToken).ConfigureAwait(false));
    }
}

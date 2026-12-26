using Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;

namespace Dewiride.Erp.Modules.Clients.Core.Taxes.Application.Queries.ListTaxDeductions;

internal sealed record TaxDeductionList(DateOnly On, IReadOnlyList<TaxDeductionTerms> Deductions);

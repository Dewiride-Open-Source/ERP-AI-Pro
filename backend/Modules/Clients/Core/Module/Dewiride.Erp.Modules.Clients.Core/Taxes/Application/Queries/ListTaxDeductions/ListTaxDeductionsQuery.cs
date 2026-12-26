using Dewiride.Erp.BuildingBlocks.Application.Queries;

namespace Dewiride.Erp.Modules.Clients.Core.Taxes.Application.Queries.ListTaxDeductions;

internal sealed record ListTaxDeductionsQuery(DateOnly? On) : IQuery<TaxDeductionList>;

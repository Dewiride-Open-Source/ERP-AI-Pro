using Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;

namespace Dewiride.Erp.Modules.Clients.Core.Taxes.Endpoints.Responses;

/// <summary>An amount up to which a client deducts no tax.</summary>
/// <param name="Measure">What is compared with the amount: singlePayment, or paymentsOfTheYear for all payments of a tax year together.</param>
/// <param name="Amount">Amount in rupees that has to be exceeded.</param>
internal sealed record TaxDeductionLimitResponse(TaxDeductionLimitMeasure Measure, decimal Amount);

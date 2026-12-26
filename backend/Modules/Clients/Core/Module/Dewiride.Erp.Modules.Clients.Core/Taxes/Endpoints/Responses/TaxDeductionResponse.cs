using Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;

namespace Dewiride.Erp.Modules.Clients.Core.Taxes.Endpoints.Responses;

/// <summary>What a client deducts from a payment to the company (TDS).</summary>
/// <param name="TaxDeduction">What the client takes the company's work for: technicalServices, professionalServices, contractWork, or nothing when it deducts none.</param>
/// <param name="Rate">Percent of the payment that is deducted; null when nothing is, and when the ERP holds no rates for the date.</param>
/// <param name="Provision">Provision of the law the deduction rests on; null with the rate.</param>
/// <param name="Limits">Amounts one of which has to be exceeded before anything is deducted; empty when there are none.</param>
internal sealed record TaxDeductionResponse(ClientTaxDeduction TaxDeduction, decimal? Rate, string? Provision, IReadOnlyList<TaxDeductionLimitResponse> Limits);

namespace Dewiride.Erp.Modules.Clients.Core.Taxes.Endpoints.Responses;

/// <summary>Everything a client can deduct tax for, with its terms on one date.</summary>
/// <param name="On">Date of the payment the terms hold for.</param>
/// <param name="Deductions">The deductions: technical services, professional services, then work under a contract.</param>
internal sealed record TaxDeductionsResponse(DateOnly On, IReadOnlyList<TaxDeductionResponse> Deductions);

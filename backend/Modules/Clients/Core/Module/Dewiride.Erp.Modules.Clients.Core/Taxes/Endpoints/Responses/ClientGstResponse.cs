using Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;

namespace Dewiride.Erp.Modules.Clients.Core.Taxes.Endpoints.Responses;

/// <summary>The GST an invoice for services to a client carries.</summary>
/// <param name="Treatment">centralAndStateTax (CGST and SGST), centralAndUnionTerritoryTax (CGST and UTGST), integratedTax (IGST), or zeroRated for an invoice without GST under a letter of undertaking.</param>
/// <param name="CompanyStateCode">GST code of the company's own State.</param>
/// <param name="CompanyStateName">Name of that State or Union Territory.</param>
/// <param name="FinancialYear">Financial year of the date, such as 2026-27.</param>
/// <param name="LetterOfUndertaking">Number of the letter of undertaking a zero-rated invoice goes out under; null otherwise.</param>
/// <param name="LetterOfUndertakingMissing">Whether the invoice carries IGST only because the company has entered no letter of undertaking for the financial year.</param>
internal sealed record ClientGstResponse(
    GstTreatment Treatment,
    string CompanyStateCode,
    string? CompanyStateName,
    string FinancialYear,
    string? LetterOfUndertaking,
    bool LetterOfUndertakingMissing);

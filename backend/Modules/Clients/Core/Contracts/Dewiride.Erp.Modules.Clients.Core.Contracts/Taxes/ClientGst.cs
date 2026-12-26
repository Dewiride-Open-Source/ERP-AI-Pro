using Dewiride.Erp.BuildingBlocks.Kernel.Time;

namespace Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;

// The GST an invoice to the client carries. LetterOfUndertaking is the number of the company's letter for FinancialYear that lets
// the invoice go without IGST; LetterOfUndertakingMissing is true when such an invoice carries IGST only because the company has
// entered none for that year.
public sealed record ClientGst(
    GstTreatment Treatment,
    string CompanyStateCode,
    FinancialYear FinancialYear,
    string? LetterOfUndertaking,
    bool LetterOfUndertakingMissing);

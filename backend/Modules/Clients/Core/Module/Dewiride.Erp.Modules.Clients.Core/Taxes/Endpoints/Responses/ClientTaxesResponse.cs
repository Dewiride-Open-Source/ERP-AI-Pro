namespace Dewiride.Erp.Modules.Clients.Core.Taxes.Endpoints.Responses;

/// <summary>The taxes of a client on one date.</summary>
/// <param name="On">Date of the invoice or the payment.</param>
/// <param name="Gst">The GST an invoice of that date carries; null until the company's own GST number is entered, and on a date on which the code of its State was not in force.</param>
/// <param name="Deduction">What the client deducts from a payment on that date; null until somebody chooses it, and always for a client outside India.</param>
internal sealed record ClientTaxesResponse(DateOnly On, ClientGstResponse? Gst, TaxDeductionResponse? Deduction);

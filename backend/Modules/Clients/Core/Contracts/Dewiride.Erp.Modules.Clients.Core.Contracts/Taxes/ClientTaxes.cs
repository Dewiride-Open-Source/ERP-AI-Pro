namespace Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;

// Gst is null until the company's own GST number is entered, and on a date on which the code of its State was not in force. Deduction
// is null until somebody chooses what the client deducts; a client outside India deducts nothing under Indian law, so it never has one.
public sealed record ClientTaxes(ClientGst? Gst, TaxDeductionTerms? Deduction);

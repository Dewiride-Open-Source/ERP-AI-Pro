using Dewiride.Erp.BuildingBlocks.Kernel.Monetary;

namespace Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;

// Rate and Provision are null when nothing is deducted and when the ERP holds no rates for the date. Tax is deducted once a payment
// or the payments of the tax year exceed any one of Limits, and then from the whole amount.
public sealed record TaxDeductionTerms(
    ClientTaxDeduction Deduction,
    Percentage? Rate,
    string? Provision,
    IReadOnlyList<TaxDeductionLimit> Limits);

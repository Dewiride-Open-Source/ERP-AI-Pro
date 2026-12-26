using Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;
using Dewiride.Erp.Modules.Compliance.StatutoryParameters.Contracts;
using Dewiride.Erp.Modules.Compliance.StatutoryParameters.Contracts.IncomeTax.Tds.Entries;
using Dewiride.Erp.Modules.Compliance.StatutoryParameters.Contracts.IncomeTax.Tds.Limits;
using Dewiride.Erp.Modules.Compliance.StatutoryParameters.Contracts.IncomeTax.Tds.Rates;

namespace Dewiride.Erp.Modules.Clients.Core.Taxes.Application;

// The rates, provisions and limits a client deducts tax by, read from the TDS parameter sets as of the date of the payment. The
// codes name the rows of those sets: fees for technical and for professional services are one entry of the Act with two rates, and
// a contractor's rate follows whether the contractor is an individual or a Hindu undivided family.
internal sealed class StatutoryDeductions(IStatutoryParameters parameters)
{
    private const string Act = "Income-tax Act, 2025";

    private const string Services = "393(1)-6(iii)";

    private const string Contractors = "393(1)-6(i)";

    private static readonly string[] ServiceLimits = ["393(1)-6(iii).limit(i)"];

    private static readonly string[] ContractorLimits = ["393(1)-6(i).limit(a)", "393(1)-6(i).limit(b)"];

    public async Task<IReadOnlyList<TaxDeductionTerms>> ListAsync(DateOnly on, bool individualOrFamily, CancellationToken cancellationToken)
    {
        var rates = await parameters.GetAsOfAsync<TdsRates>(on, cancellationToken).ConfigureAwait(false);
        var entries = await parameters.GetAsOfAsync<TdsEntries>(on, cancellationToken).ConfigureAwait(false);
        var limits = await parameters.GetAsOfAsync<TdsThresholdLimits>(on, cancellationToken).ConfigureAwait(false);

        return
        [
            Terms(ClientTaxDeduction.TechnicalServices, "393(1)-6(iii).D(a)", Services, ServiceLimits),
            Terms(ClientTaxDeduction.ProfessionalServices, "393(1)-6(iii).D(b)", Services, ServiceLimits),
            Terms(ClientTaxDeduction.ContractWork, individualOrFamily ? "393(1)-6(i).D(a)" : "393(1)-6(i).D(b)", Contractors, ContractorLimits),
        ];

        TaxDeductionTerms Terms(ClientTaxDeduction deduction, string rate, string entry, string[] limitCodes)
        {
            if (rates is null || entries is null || limits is null)
            {
                return new(deduction, Rate: null, Provision: null, Limits: []);
            }

            return new(
                deduction,
                rates.Rates.Single(row => string.Equals(row.Rate, rate, StringComparison.Ordinal)).Percent,
                $"{Act}, {entries.Entries.Single(row => string.Equals(row.Entry, entry, StringComparison.Ordinal)).Citation}",
                [.. limitCodes.Select(code => LimitOf(limits.Limits.Single(row => string.Equals(row.Limit, code, StringComparison.Ordinal))))]);
        }
    }

    public async Task<TaxDeductionTerms> FindAsync(ClientTaxDeduction deduction, DateOnly on, bool individualOrFamily, CancellationToken cancellationToken)
    {
        if (deduction == ClientTaxDeduction.Nothing)
        {
            return new(deduction, Rate: null, Provision: null, Limits: []);
        }

        var terms = await ListAsync(on, individualOrFamily, cancellationToken).ConfigureAwait(false);

        return terms.Single(candidate => candidate.Deduction == deduction);
    }

    private static TaxDeductionLimit LimitOf(TdsThresholdLimit limit) =>
        limit is { Test: TdsLimitTest.Exceeds, Amount: { } amount }
            ? new(MeasureOf(limit), amount)
            : throw new InvalidOperationException($"The limit {limit.Limit} of the {Act} is no amount that a payment must exceed.");

    private static TaxDeductionLimitMeasure MeasureOf(TdsThresholdLimit limit) => limit.Measure switch
    {
        TdsLimitMeasure.SingleSum => TaxDeductionLimitMeasure.SinglePayment,
        TdsLimitMeasure.AmountOrAggregate or TdsLimitMeasure.AggregateOfSums => TaxDeductionLimitMeasure.PaymentsOfTheYear,
        _ => throw new InvalidOperationException($"The limit {limit.Limit} of the {Act} counts neither one payment nor the payments of a tax year."),
    };
}

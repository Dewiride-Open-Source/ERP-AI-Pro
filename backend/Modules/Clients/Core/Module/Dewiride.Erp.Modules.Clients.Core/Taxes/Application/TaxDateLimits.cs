namespace Dewiride.Erp.Modules.Clients.Core.Taxes.Application;

// The company's letter of undertaking is looked up by the financial year of the date, and every date between these two lies in one.
internal static class TaxDateLimits
{
    public const string First = "0001-04-01";

    public const string Last = "9999-03-31";
}

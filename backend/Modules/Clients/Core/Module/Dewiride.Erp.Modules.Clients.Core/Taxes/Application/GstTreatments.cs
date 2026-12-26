using Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;
using Dewiride.Erp.Modules.Clients.Core.Taxes.Domain;

namespace Dewiride.Erp.Modules.Clients.Core.Taxes.Application;

internal static class GstTreatments
{
    public static GstTreatment ToTreatment(GstCharge charge) => charge switch
    {
        GstCharge.CentralAndStateTax => GstTreatment.CentralAndStateTax,
        GstCharge.CentralAndUnionTerritoryTax => GstTreatment.CentralAndUnionTerritoryTax,
        GstCharge.IntegratedTax => GstTreatment.IntegratedTax,
        GstCharge.ZeroRated => GstTreatment.ZeroRated,
        _ => throw new ArgumentOutOfRangeException(nameof(charge), charge, null),
    };
}

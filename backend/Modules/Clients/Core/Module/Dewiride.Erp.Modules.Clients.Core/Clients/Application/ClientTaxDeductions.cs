using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application;

internal static class ClientTaxDeductions
{
    public static WithheldTax ToWithheldTax(ClientTaxDeduction deduction) => deduction switch
    {
        ClientTaxDeduction.TechnicalServices => WithheldTax.TechnicalServices,
        ClientTaxDeduction.ProfessionalServices => WithheldTax.ProfessionalServices,
        ClientTaxDeduction.ContractWork => WithheldTax.ContractWork,
        ClientTaxDeduction.Nothing => WithheldTax.Nothing,
        _ => throw new ArgumentOutOfRangeException(nameof(deduction), deduction, null),
    };

    public static ClientTaxDeduction ToTaxDeduction(WithheldTax withheld) => withheld switch
    {
        WithheldTax.TechnicalServices => ClientTaxDeduction.TechnicalServices,
        WithheldTax.ProfessionalServices => ClientTaxDeduction.ProfessionalServices,
        WithheldTax.ContractWork => ClientTaxDeduction.ContractWork,
        WithheldTax.Nothing => ClientTaxDeduction.Nothing,
        _ => throw new ArgumentOutOfRangeException(nameof(withheld), withheld, null),
    };
}

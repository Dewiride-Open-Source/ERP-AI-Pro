using Dewiride.Erp.Modules.Clients.Core.Taxes.Domain;
using Dewiride.Erp.Modules.Finance.Core.Contracts.GstRegistrations;

namespace Dewiride.Erp.Modules.Clients.Core.Taxes.Application;

// Until its GST number is entered the company counts as a company, which is what the ERP is made for, and not as an individual or
// a family.
internal static class CompanyStatus
{
    public static bool IsIndividualOrFamily(CompanyGst? company) => company is not null && PermanentAccountHolder.IsIndividualOrFamily(company.Gstin);
}

namespace Dewiride.Erp.Modules.Finance.Core.Contracts.GstRegistrations;

// A letter of undertaking holds for one financial year, so the answer is for a date. Null means nobody has entered the company's
// GST number yet.
public interface ICompanyGst
{
    Task<CompanyGst?> FindAsync(DateOnly on, CancellationToken cancellationToken);
}

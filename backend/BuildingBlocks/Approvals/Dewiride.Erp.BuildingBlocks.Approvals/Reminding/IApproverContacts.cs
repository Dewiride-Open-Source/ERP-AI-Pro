using Dewiride.Erp.BuildingBlocks.Kernel.Access;

namespace Dewiride.Erp.BuildingBlocks.Approvals.Reminding;

// The people's names and work emails are a module's, so that module answers whom the ERP can write to about a request, each known
// by their Microsoft Entra object id. A person whose record does not let them sign in, or whom the ERP holds no record of, is left
// out, so either answer can be empty. No step waits for the employees, so their role is never asked for. The module's pages are what
// the emails open, so it also answers whether anyone is written to now: a step's notice waits for that to be so.
public interface IApproverContacts
{
    Task<bool> AreWrittenToAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<ApproverContact>> ContactsOfAsync(IReadOnlyCollection<Guid> objectIds, CancellationToken cancellationToken);

    Task<IReadOnlyList<ApproverContact>> HoldersOfAsync(ErpRole role, CancellationToken cancellationToken);
}

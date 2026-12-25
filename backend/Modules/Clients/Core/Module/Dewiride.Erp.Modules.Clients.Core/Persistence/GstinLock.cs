using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Persistence.UnitOfWork;

namespace Dewiride.Erp.Modules.Clients.Core.Persistence;

// Two saves of one GSTIN at the same moment would both find that no client has it. The unique index would then refuse the
// second with an error that quotes the GSTIN, which holds the client's PAN, and that EF Core writes to the log. So every save
// of a client with a GSTIN takes this lock before it looks for another client that has it. All of them take the same one,
// because SQL Server shows the name of a lock to whoever looks at its locks.
internal static class GstinLock
{
    public const string Resource = "clients_core.gstins";

    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    public static readonly Error Busy = Error.Conflict(EfUnitOfWork.ConcurrencyConflictCode, "Another client with a GSTIN is being saved; try again.");

    public static Task<bool> TryAcquireAsync(CoreDbContext context, CancellationToken cancellationToken) =>
        TransactionLocks.TryAcquireExclusiveAsync(context, Resource, Timeout, cancellationToken);
}

using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Persistence.UnitOfWork;

namespace Dewiride.Erp.Modules.Identity.Users.Persistence;

// Two people added with one work email at the same moment would both find that nobody has it. The unique index would then refuse
// the second with an error that quotes the address and that EF Core writes to the log, and it holds only for records linked to
// no Entra account. So registering and inviting a person take this lock before they look for another record with the email. All
// of them take the same one, because SQL Server shows the name of a lock to whoever looks at its locks.
internal static class WorkEmailLock
{
    public const string Resource = "identity_users.work-emails";

    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    public static readonly Error Busy = Error.Conflict(EfUnitOfWork.ConcurrencyConflictCode, "Another person is being added; try again.");

    public static Task<bool> TryAcquireAsync(UsersDbContext context, CancellationToken cancellationToken) =>
        TransactionLocks.TryAcquireExclusiveAsync(context, Resource, Timeout, cancellationToken);
}

using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Persistence.UnitOfWork;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;

namespace Dewiride.Erp.Modules.Clients.Core.Persistence;

// Two saves of one email at the same moment would both find that no contact of the client has it. The unique index would then
// refuse the second with an error that quotes the email and that EF Core writes to the log. So every save of a contact with an
// email takes this lock before it looks for another contact of the client that has it. The lock is named after the client's id,
// because SQL Server shows the name of a lock to whoever looks at its locks.
internal static class ContactEmailLock
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    public static readonly Error Busy = Error.Conflict(EfUnitOfWork.ConcurrencyConflictCode, "Another contact of this client is being saved; try again.");

    public static string ResourceOf(ClientId client) => $"clients_core.contacts.{client.Value:D}";

    public static Task<bool> TryAcquireAsync(CoreDbContext context, ClientId client, CancellationToken cancellationToken) =>
        TransactionLocks.TryAcquireExclusiveAsync(context, ResourceOf(client), Timeout, cancellationToken);
}

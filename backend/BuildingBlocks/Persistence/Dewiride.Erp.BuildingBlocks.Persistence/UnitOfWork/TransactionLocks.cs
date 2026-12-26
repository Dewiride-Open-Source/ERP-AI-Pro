using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.BuildingBlocks.Persistence.UnitOfWork;

// A rule that reads rows other writes change, such as one over a whole tree, holds only while those writes are checked one
// after the other, so such a write first takes an application lock of its transaction. The lock ends with the transaction,
// committed or rolled back, and a retry of the unit of work takes it again. sp_getapplock answers 0 or 1 when it grants the
// lock and a negative number when it does not: a timeout, a cancellation, a deadlock victim or a parameter error. The command
// that waits for the lock may take longer than the wait, whatever the command timeout of the context, so a wait in vain is an
// answer and never a failed command.
public static class TransactionLocks
{
    public const int ResourceMaxLength = 255;

    private const int SecondsBeyondTheWait = 30;

    public static async Task<bool> TryAcquireExclusiveAsync(DbContext context, string resource, TimeSpan timeout, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(resource);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(resource.Length, ResourceMaxLength, nameof(resource));
        ArgumentOutOfRangeException.ThrowIfLessThan(timeout, TimeSpan.Zero);

        if (context.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("An application lock belongs to a transaction; begin one first, as the unit of work does.");
        }

        var wait = (int)Math.Min(timeout.TotalMilliseconds, int.MaxValue);
        var result = new SqlParameter("@result", SqlDbType.Int) { Direction = ParameterDirection.Output };
        var commandTimeout = context.Database.GetCommandTimeout();
        context.Database.SetCommandTimeout((wait / 1000) + SecondsBeyondTheWait);
        try
        {
            await context.Database.ExecuteSqlRawAsync(
                "EXEC @result = sp_getapplock @Resource = @resource, @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = @timeout",
                [
                    result,
                    new SqlParameter("@resource", SqlDbType.NVarChar, ResourceMaxLength) { Value = resource },
                    new SqlParameter("@timeout", SqlDbType.Int) { Value = wait },
                ],
                cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            context.Database.SetCommandTimeout(commandTimeout);
        }

        return result.Value is int granted && granted >= 0;
    }
}

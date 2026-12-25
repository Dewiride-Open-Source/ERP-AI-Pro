using System.Security.Cryptography;
using Dewiride.Erp.BuildingBlocks.Encryption.Fields;
using Dewiride.Erp.BuildingBlocks.Idempotency.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.BuildingBlocks.Idempotency.Storage;

// The body of a response may show what the request sent, and a fingerprint could be matched by trying every number a request
// may hold, so the database keeps both protected, and each for its own row, so that a response copied into another person's row
// does not open.
internal sealed class SqlIdempotencyStore(IdempotencyDbContext context, IFieldProtector protector) : IIdempotencyStore
{
    private const int UniqueIndexViolation = 2601;

    private const int UniqueConstraintViolation = 2627;

    private const int MaxAttempts = 3;

    internal static string FingerprintPurpose(Guid actorId, Guid key) => $"platform.idempotency.keys.fingerprint/{actorId:D}/{key:D}";

    internal static string BodyPurpose(Guid actorId, Guid key) => $"platform.idempotency.keys.body/{actorId:D}/{key:D}";

    public async Task<BeginOutcome> BeginAsync(Guid actorId, Guid key, byte[] fingerprint, DateTimeOffset now, DateTimeOffset expiresAt, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(fingerprint);
        ArgumentOutOfRangeException.ThrowIfNotEqual(fingerprint.Length, IdempotencyRecord.FingerprintLength, nameof(fingerprint));

        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            if (await TryInsertAsync(actorId, key, fingerprint, now, expiresAt, cancellationToken).ConfigureAwait(false))
            {
                return BeginOutcome.Started;
            }

            var existing = await context.Records.AsNoTracking().SingleOrDefaultAsync(r => r.ActorId == actorId && r.Key == key, cancellationToken).ConfigureAwait(false);
            if (existing is null)
            {
                continue;
            }

            if (existing.ExpiresAt <= now && attempt == 0)
            {
                await context.Records.Where(r => r.ActorId == actorId && r.Key == key && r.ExpiresAt <= now).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
                continue;
            }

            if (!CryptographicOperations.FixedTimeEquals(protector.Unprotect(existing.Fingerprint, FingerprintPurpose(actorId, key)), fingerprint))
            {
                return new BeginOutcome(BeginState.FingerprintMismatch);
            }

            return existing.Status == IdempotencyStatus.Completed ? new BeginOutcome(BeginState.Completed, ResponseOf(existing)) : new BeginOutcome(BeginState.InProgress);
        }

        throw new InvalidOperationException($"Idempotency key {key} for actor {actorId} could not be claimed after {MaxAttempts} attempts.");
    }

    public Task CompleteAsync(Guid actorId, Guid key, StoredResponse response, DateTimeOffset now, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(response);

        var protectedBody = response.Body is null ? null : protector.Protect(response.Body, BodyPurpose(actorId, key));

        return context.Records
            .Where(r => r.ActorId == actorId && r.Key == key && r.Status == IdempotencyStatus.InProgress)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(r => r.Status, IdempotencyStatus.Completed)
                    .SetProperty(r => r.StatusCode, response.StatusCode)
                    .SetProperty(r => r.ContentType, response.ContentType)
                    .SetProperty(r => r.Location, response.Location)
                    .SetProperty(r => r.Body, protectedBody)
                    .SetProperty(r => r.CompletedAt, now),
                cancellationToken);
    }

    public Task AbandonAsync(Guid actorId, Guid key, CancellationToken cancellationToken) =>
        context.Records
            .Where(r => r.ActorId == actorId && r.Key == key && r.Status == IdempotencyStatus.InProgress)
            .ExecuteDeleteAsync(cancellationToken);

    public Task<int> DeleteExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken) =>
        context.Records.Where(r => r.ExpiresAt <= now).ExecuteDeleteAsync(cancellationToken);

    private StoredResponse ResponseOf(IdempotencyRecord record) =>
        new(record.StatusCode!.Value, record.ContentType, record.Location, record.Body is null ? null : protector.Unprotect(record.Body, BodyPurpose(record.ActorId, record.Key)));

    private async Task<bool> TryInsertAsync(Guid actorId, Guid key, byte[] fingerprint, DateTimeOffset now, DateTimeOffset expiresAt, CancellationToken cancellationToken)
    {
        var record = IdempotencyRecord.Start(actorId, key, protector.Protect(fingerprint, FingerprintPurpose(actorId, key)), now, expiresAt);
        context.Records.Add(record);
        try
        {
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: UniqueIndexViolation or UniqueConstraintViolation })
        {
            context.Entry(record).State = EntityState.Detached;
            return false;
        }
    }
}

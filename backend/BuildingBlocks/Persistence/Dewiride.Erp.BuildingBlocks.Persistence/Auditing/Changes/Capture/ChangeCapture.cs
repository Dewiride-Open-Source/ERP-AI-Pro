using System.Runtime.CompilerServices;
using Dewiride.Erp.BuildingBlocks.Kernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Update;

namespace Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes.Capture;

// The capture runs in SavingChangesAsync after the stamps, so a soft delete arrives as an update that sets IsDeleted and a
// restore as one that clears it. Its records ride in the same save as the changes: the execution strategy resends them with
// the changes when it retries the save, and the unit of work, which clears the change tracker before it runs a command again,
// has them captured afresh. A save that does not complete leaves them tracked, so the records the capture added to a context
// are forgotten when its save ends and again before its next save captures anything. The values are read from EF Core's update
// entries, the only public view that tells whether a row was without an optional complex value before the change.
internal static class ChangeCapture
{
    private static readonly ConditionalWeakTable<DbContext, List<ChangeRecord>> Captured = new();

    public static void Forget(DbContext? context)
    {
        if (context is null || !Captured.TryGetValue(context, out var records) || records.Count == 0)
        {
            return;
        }

        // A save refused for concurrency forgets its records while it still runs, when detecting changes would read state the
        // save has not finished with; a record never changes once captured, so nothing needs detecting.
        var changeTracker = context.ChangeTracker;
        var detectsChanges = changeTracker.AutoDetectChangesEnabled;
        changeTracker.AutoDetectChangesEnabled = false;
        try
        {
            foreach (var record in records)
            {
                context.Entry(record).State = EntityState.Detached;
            }

            records.Clear();
        }
        finally
        {
            changeTracker.AutoDetectChangesEnabled = detectsChanges;
        }
    }

    public static void RefuseRewrites(ChangeTracker changeTracker)
    {
        ArgumentNullException.ThrowIfNull(changeTracker);

        var rewrite = changeTracker.Entries<IAppendOnly>().FirstOrDefault(entry => entry.State is EntityState.Modified or EntityState.Deleted);
        if (rewrite is not null)
        {
            throw new InvalidOperationException($"{rewrite.Metadata.DisplayName()} is append-only: a saved row is never updated or deleted through the change tracker, and only the retention of its table deletes rows.");
        }
    }

    public static void Record(DbContext context, ChangeStamp stamp)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!context.ChangeTracker.HasChanges())
        {
            return;
        }

        List<ChangeRecord>? records = null;
        foreach (var entry in context.GetService<IUpdateAdapterFactory>().Create().Entries.ToList())
        {
            if (entry.EntityState is EntityState.Added or EntityState.Modified or EntityState.Deleted
                && RecordedEntityTypes.IsRecorded(entry.EntityType)
                && Capture(entry, RecordedEntityType.Of(entry.EntityType), stamp) is { } record)
            {
                (records ??= []).Add(record);
            }
        }

        if (records is null)
        {
            return;
        }

        if (context.Model.FindEntityType(typeof(ChangeRecord)) is null)
        {
            throw new InvalidOperationException($"{context.GetType().Name} saves changes of recorded types but maps no change records; derive it from {nameof(ModuleDbContext)}, which maps them.");
        }

        context.AddRange(records);
        Captured.GetOrCreateValue(context).AddRange(records);
    }

    private static ChangeRecord? Capture(IUpdateEntry entry, RecordedEntityType type, ChangeStamp stamp)
    {
        switch (entry.EntityState)
        {
            case EntityState.Added:
                return Create(entry, type, stamp, ChangeOperation.Created, [.. type.Properties.Select(property => ChangedValue.Added(property, CurrentOf(entry, property)))], original: false);
            case EntityState.Deleted:
                return Create(entry, type, stamp, ChangeOperation.Deleted, [.. type.Properties.Select(property => ChangedValue.Removed(property, OriginalOf(entry, property)))], original: true);
            default:
                var operation = OperationOf(entry, type);
                var changed = Changed(entry, type);

                return operation == ChangeOperation.Updated && changed.Count == 0 ? null : Create(entry, type, stamp, operation, changed, original: false);
        }
    }

    private static ChangeOperation OperationOf(IUpdateEntry entry, RecordedEntityType type)
    {
        if (!type.IsSoftDeletable)
        {
            return ChangeOperation.Updated;
        }

        var isDeleted = entry.EntityType.FindProperty(nameof(ISoftDeletable.IsDeleted))!;

        return (wasDeleted: entry.GetOriginalValue(isDeleted) is true, deleted: entry.GetCurrentValue(isDeleted) is true) switch
        {
            (false, true) => ChangeOperation.Deleted,
            (true, false) => ChangeOperation.Restored,
            _ => ChangeOperation.Updated,
        };
    }

    private static List<ChangedValue> Changed(IUpdateEntry entry, RecordedEntityType type)
    {
        var changed = new List<ChangedValue>();
        foreach (var property in type.Properties.Where(property => entry.IsModified(property.Property)))
        {
            var (before, after) = (OriginalOf(entry, property), CurrentOf(entry, property));
            if (!property.Property.GetValueComparer().Equals(before, after))
            {
                changed.Add(ChangedValue.Changed(property, before, after));
            }
        }

        return changed;
    }

    // A member of a complex value the row is without reads as the default of its type, which would record an amount nobody entered
    // as zero.
    private static object? CurrentOf(IUpdateEntry entry, RecordedProperty property) =>
        property.OptionalValuesAround.Any(value => entry.GetCurrentValue(value) is null) ? null : entry.GetCurrentValue(property.Property);

    private static object? OriginalOf(IUpdateEntry entry, RecordedProperty property) =>
        property.OptionalValuesAround.Any(value => entry.GetOriginalValue(value) is null) ? null : entry.GetOriginalValue(property.Property);

    private static ChangeRecord Create(IUpdateEntry entry, RecordedEntityType type, ChangeStamp stamp, ChangeOperation operation, List<ChangedValue> values, bool original)
    {
        var entityId = IdOf(entry, type.KeyProperty, original);
        var (subjectKey, subjectId) = SubjectOf(entry, type.Subject, original) ?? (type.Key, entityId);

        return ChangeRecord.Record(stamp, operation, type.Key, entityId, subjectKey, subjectId, ChangeValueWriter.Write(values), checked((short)values.Count));
    }

    private static (string Key, Guid Id)? SubjectOf(IUpdateEntry entry, RecordedSubject? subject, bool original)
    {
        if (subject is null)
        {
            return null;
        }

        if (subject.Key is { } known)
        {
            return (known, IdOf(entry, subject.IdProperty, original));
        }

        return (HeldBy(entry, subject.KeyProperty!, original), HeldBy(entry, subject.IdProperty, original)) switch
        {
            (null, null) => null,
            (string key, Guid id) when ChangeRecordConventions.IsWellFormedKey(key) => (key, id),
            _ => throw new InvalidOperationException($"{entry.EntityType.DisplayName()} names no record with {subject.KeyProperty!.Name} and {subject.IdProperty.Name}; set both, the first to the record's change key, or neither."),
        };
    }

    private static Guid IdOf(IUpdateEntry entry, IProperty property, bool original) =>
        HeldBy(entry, property, original) is Guid id
            ? id
            : throw new InvalidOperationException($"{entry.EntityType.DisplayName()}.{property.Name} holds no Guid, so the change cannot name its row.");

    private static object? HeldBy(IUpdateEntry entry, IProperty property, bool original)
    {
        if (entry.HasTemporaryValue(property))
        {
            throw new InvalidOperationException($"{entry.EntityType.DisplayName()}.{property.Name} has no value until the save, so the change cannot name its row; set it in code.");
        }

        var held = original ? entry.GetOriginalValue(property) : entry.GetCurrentValue(property);

        return held is not null && property.GetValueConverter() is { } converter ? converter.ConvertToProvider(held) : held;
    }
}

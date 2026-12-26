using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;

namespace Dewiride.Erp.BuildingBlocks.Attachments.Records;

// The record a stored file belongs to, by the change key of its type and its id. The changes of the file are filed under it, and the
// module that keeps it decides who may see and change its files (IRecordFiles).
public sealed record OwningRecord
{
    public OwningRecord(string type, Guid id)
    {
        if (!ChangeRecordConventions.IsWellFormedKey(type))
        {
            throw new ArgumentException($"'{type}' is no change key, so no record of that type can own a file.", nameof(type));
        }

        ArgumentOutOfRangeException.ThrowIfEqual(id, Guid.Empty);

        Type = type;
        Id = id;
    }

    public string Type { get; }

    public Guid Id { get; }
}

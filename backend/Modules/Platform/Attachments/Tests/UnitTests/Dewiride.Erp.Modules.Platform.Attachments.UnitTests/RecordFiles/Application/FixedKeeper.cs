using Dewiride.Erp.BuildingBlocks.Attachments.Records;

namespace Dewiride.Erp.Modules.Platform.Attachments.UnitTests.RecordFiles.Application;

// Gives one kind of rights on every record of its type, and keeps what it was asked.
internal sealed class FixedKeeper(RecordFileRights rights, string recordType = FixedKeeper.PapersKey) : IRecordFiles
{
    public const string PapersKey = "platform.attachments.papers";

    public string RecordType { get; } = recordType;

    public Guid? AskedFor { get; private set; }

    public Func<string, bool>? CallerHolds { get; private set; }

    public Task<RecordFileRights> RightsAsync(Guid recordId, Func<string, bool> holdsPermission, CancellationToken cancellationToken)
    {
        AskedFor = recordId;
        CallerHolds = holdsPermission;

        return Task.FromResult(rights);
    }
}

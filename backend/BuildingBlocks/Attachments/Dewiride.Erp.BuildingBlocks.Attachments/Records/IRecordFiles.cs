namespace Dewiride.Erp.BuildingBlocks.Attachments.Records;

// What the module that keeps a type of record answers about the files of one of its records: whether the caller, who holds the
// permissions holdsPermission says, may see them or also add and remove them. A record that does not exist, is deleted or is none of
// the caller's business answers None alike, so a caller cannot tell them apart.
public interface IRecordFiles
{
    string RecordType { get; }

    Task<RecordFileRights> RightsAsync(Guid recordId, Func<string, bool> holdsPermission, CancellationToken cancellationToken);
}

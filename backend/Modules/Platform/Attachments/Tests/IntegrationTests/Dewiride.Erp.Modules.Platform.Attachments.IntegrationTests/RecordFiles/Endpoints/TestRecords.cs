using Dewiride.Erp.BuildingBlocks.Attachments.Records;
using Dewiride.Erp.Modules.Platform.Attachments.Contracts.Files;

namespace Dewiride.Erp.Modules.Platform.Attachments.IntegrationTests.RecordFiles.Endpoints;

// Stands in for the module that keeps a type of record: whoever may delete stored files changes the files of its records, whoever may
// read stored files sees them, and nobody sees those of the hidden record.
internal sealed class TestRecords(string recordType) : IRecordFiles
{
    public const string PapersKey = "platform.attachments.papers";

    public const string RunsKey = "platform.jobs.papers";

    public static Guid Hidden { get; } = Guid.CreateVersion7();

    public string RecordType { get; } = recordType;

    public static void Register(IServiceCollection services)
    {
        services.AddSingleton<IRecordFiles>(new TestRecords(PapersKey));
        services.AddSingleton<IRecordFiles>(new TestRecords(RunsKey));
    }

    public Task<RecordFileRights> RightsAsync(Guid recordId, Func<string, bool> holdsPermission, CancellationToken cancellationToken) =>
        Task.FromResult(
            recordId == Hidden ? RecordFileRights.None
            : holdsPermission(AttachmentsPermissions.Delete) ? RecordFileRights.Change
            : holdsPermission(AttachmentsPermissions.Read) ? RecordFileRights.Read
            : RecordFileRights.None);
}

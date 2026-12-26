using Dewiride.Erp.BuildingBlocks.Attachments.Records;
using Dewiride.Erp.BuildingBlocks.Modules;
using Dewiride.Erp.Modules.Platform.Attachments.RecordFiles.Application;

namespace Dewiride.Erp.Modules.Platform.Attachments.UnitTests.RecordFiles.Application;

internal static class Access
{
    public static RequestedRecord Paper { get; } = new(FixedKeeper.PapersKey, Guid.CreateVersion7(), _ => false);

    public static OwningRecord OwnerOfPaper { get; } = new(FixedKeeper.PapersKey, Paper.Id);

    public static RecordFileAccess With(RecordFileRights rights) => With([new FixedKeeper(rights)]);

    public static RecordFileAccess With(IRecordFiles[] keepers, bool moduleIsOn = true) =>
        new(keepers, new ModuleCatalog([new AttachmentsModule()]), new FixedFeatures(moduleIsOn));
}

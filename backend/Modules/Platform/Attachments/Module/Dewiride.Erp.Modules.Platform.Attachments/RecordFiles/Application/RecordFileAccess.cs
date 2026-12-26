using Dewiride.Erp.BuildingBlocks.Attachments.Domain;
using Dewiride.Erp.BuildingBlocks.Attachments.Records;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Modules;
using Microsoft.FeatureManagement;

namespace Dewiride.Erp.Modules.Platform.Attachments.RecordFiles.Application;

// The files of a record are reached by the rights its module gives on that record, and like the module's own routes only while its flag
// is on; a type of record no module keeps files of, a module switched off and a record the caller may not see answer alike.
internal sealed class RecordFileAccess(IEnumerable<IRecordFiles> keepers, ModuleCatalog modules, IVariantFeatureManagerSnapshot features)
{
    public async Task<Result<OwningRecord>> RequireAsync(RequestedRecord record, RecordFileRights needed, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(record);

        var keeper = keepers.FirstOrDefault(candidate => string.Equals(candidate.RecordType, record.Type, StringComparison.Ordinal));
        if (keeper is null || !await IsOnAsync(record.Type, cancellationToken).ConfigureAwait(false))
        {
            return AttachmentErrors.RecordNotFound;
        }

        return await keeper.RightsAsync(record.Id, record.CallerHolds, cancellationToken).ConfigureAwait(false) switch
        {
            RecordFileRights.None => AttachmentErrors.RecordNotFound,
            var rights when rights < needed => AttachmentErrors.RecordChangeForbidden,
            _ => new OwningRecord(record.Type, record.Id),
        };
    }

    private async Task<bool> IsOnAsync(string recordType, CancellationToken cancellationToken) =>
        modules.Modules.FirstOrDefault(module => recordType.StartsWith(module.Descriptor.PermissionPrefix, StringComparison.Ordinal)) is { } owner
        && await features.IsEnabledAsync(owner.Descriptor.FeatureFlag, cancellationToken).ConfigureAwait(false);
}

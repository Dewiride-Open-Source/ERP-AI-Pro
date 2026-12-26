using Dewiride.Erp.BuildingBlocks.Attachments.Records;
using Dewiride.Erp.Modules.Clients.Core.Contracts;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.Integration;

// The files of a contract, such as the signed agreement: whoever reads the client sees them, and whoever changes the client adds and
// removes them. Nobody sees the files of a deleted contract, or of a contract of a deleted client.
internal sealed class EngagementFiles(CoreDbContext context) : IRecordFiles
{
    public string RecordType { get; } = ChangeKeys.Of<Engagement>(context);

    public async Task<RecordFileRights> RightsAsync(Guid recordId, Func<string, bool> holdsPermission, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(holdsPermission);

        if (!holdsPermission(CorePermissions.ReadClients))
        {
            return RecordFileRights.None;
        }

        var id = EngagementId.From(recordId);
        var isKept = await context.Engagements
            .AnyAsync(e => e.Id == id && context.Clients.Any(c => c.Id == e.ClientId), cancellationToken)
            .ConfigureAwait(false);

        return !isKept ? RecordFileRights.None
            : holdsPermission(CorePermissions.ChangeClients) ? RecordFileRights.Change
            : RecordFileRights.Read;
    }
}

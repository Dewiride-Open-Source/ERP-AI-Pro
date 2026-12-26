using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.Modules.Clients.Core.Persistence;

namespace Dewiride.Erp.Modules.Clients.Core.Integration;

// The change keys are the ones the entity configurations declare, read from the model rather than written twice.
internal static class ChangeKeys
{
    public static string Of<TEntity>(CoreDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return context.Model.FindEntityType(typeof(TEntity)) is { } entityType && RecordedEntityTypes.KeyOf(entityType) is { } key
            ? key
            : throw new InvalidOperationException($"{nameof(CoreDbContext)} maps no change key for {typeof(TEntity).Name}.");
    }
}

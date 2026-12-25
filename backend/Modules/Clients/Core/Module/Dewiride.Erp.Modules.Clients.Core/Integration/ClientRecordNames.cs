using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.BuildingBlocks.Persistence.Conventions;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.Integration;

// The change key is the one the entity configuration declares, read from the model rather than written twice. A deleted client
// keeps its name in the history.
internal sealed class ClientRecordNames : IRecordNames
{
    private readonly CoreDbContext _context;

    private readonly string _key;

    public ClientRecordNames(CoreDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        _context = context;
        _key = context.Model.FindEntityType(typeof(Client)) is { } recorded && RecordedEntityTypes.KeyOf(recorded) is { } key
            ? key
            : throw new InvalidOperationException($"{nameof(CoreDbContext)} maps no change key for {nameof(Client)}.");
        EntityTypes = new HashSet<string>(StringComparer.Ordinal) { _key };
    }

    public IReadOnlySet<string> EntityTypes { get; }

    public async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(string entityType, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ids);
        if (!string.Equals(entityType, _key, StringComparison.Ordinal))
        {
            throw new ArgumentException($"{nameof(ClientRecordNames)} names {_key} only, not {entityType}.", nameof(entityType));
        }

        var recordIds = ids.Select(ClientId.From).ToList();
        var named = await _context.Clients
            .AsNoTracking()
            .IncludeDeleted()
            .Where(c => recordIds.Contains(c.Id))
            .Select(c => new { c.Id, c.LegalName })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return named.ToDictionary(c => c.Id.Value, c => c.LegalName);
    }
}

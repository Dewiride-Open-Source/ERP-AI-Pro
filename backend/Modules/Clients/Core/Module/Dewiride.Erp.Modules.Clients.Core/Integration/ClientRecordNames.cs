using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.BuildingBlocks.Persistence.Conventions;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Domain;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.Integration;

// The change keys are the ones the entity configurations declare, read from the model rather than written twice. A deleted
// client or contact keeps its name in the history.
internal sealed class ClientRecordNames : IRecordNames
{
    private readonly CoreDbContext _context;

    private readonly string _clients;

    private readonly string _contacts;

    public ClientRecordNames(CoreDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        _context = context;
        _clients = KeyOf<Client>(context);
        _contacts = KeyOf<Contact>(context);
        EntityTypes = new HashSet<string>(StringComparer.Ordinal) { _clients, _contacts };
    }

    public IReadOnlySet<string> EntityTypes { get; }

    public async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(string entityType, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ids);

        if (string.Equals(entityType, _clients, StringComparison.Ordinal))
        {
            var clientIds = ids.Select(ClientId.From).ToList();
            var clients = await _context.Clients
                .AsNoTracking()
                .IncludeDeleted()
                .Where(c => clientIds.Contains(c.Id))
                .Select(c => new { c.Id, c.LegalName })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            return clients.ToDictionary(c => c.Id.Value, c => c.LegalName);
        }

        if (string.Equals(entityType, _contacts, StringComparison.Ordinal))
        {
            var contactIds = ids.Select(ContactId.From).ToList();
            var contacts = await _context.Contacts
                .AsNoTracking()
                .IncludeDeleted()
                .Where(c => contactIds.Contains(c.Id))
                .Select(c => new { c.Id, c.Name })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            return contacts.ToDictionary(c => c.Id.Value, c => c.Name);
        }

        throw new ArgumentException($"{nameof(ClientRecordNames)} names {_clients} and {_contacts} only, not {entityType}.", nameof(entityType));
    }

    private static string KeyOf<TEntity>(CoreDbContext context) =>
        context.Model.FindEntityType(typeof(TEntity)) is { } entityType && RecordedEntityTypes.KeyOf(entityType) is { } key
            ? key
            : throw new InvalidOperationException($"{nameof(CoreDbContext)} maps no change key for {typeof(TEntity).Name}.");
}

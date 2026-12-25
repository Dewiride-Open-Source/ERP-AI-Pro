using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Domain;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.Integration;

// The change key is the one the entity configuration declares, read from the model rather than written twice.
internal sealed class NoteRecordNames : IRecordNames
{
    private readonly NotebookDbContext _context;

    private readonly string _key;

    public NoteRecordNames(NotebookDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        _context = context;
        _key = context.Model.FindEntityType(typeof(Note)) is { } recorded && RecordedEntityTypes.KeyOf(recorded) is { } key
            ? key
            : throw new InvalidOperationException($"{nameof(NotebookDbContext)} maps no change key for {nameof(Note)}.");
        EntityTypes = new HashSet<string>(StringComparer.Ordinal) { _key };
    }

    public IReadOnlySet<string> EntityTypes { get; }

    public async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(string entityType, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ids);
        if (!string.Equals(entityType, _key, StringComparison.Ordinal))
        {
            throw new ArgumentException($"{nameof(NoteRecordNames)} names {_key} only, not {entityType}.", nameof(entityType));
        }

        var recordIds = ids.Select(NoteId.From).ToList();
        var named = await _context.Notes
            .AsNoTracking()
            .Where(e => recordIds.Contains(e.Id))
            .Select(e => new { e.Id, e.Name })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return named.ToDictionary(e => e.Id.Value, e => e.Name);
    }
}

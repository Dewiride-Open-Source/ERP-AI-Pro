using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Domain;
using Dewiride.Erp.Modules.Finance.Core.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Finance.Core.Integration;

// A letter of undertaking is named by its financial year, of which the company has one letter. A deleted letter leaves no row to name
// it by, and its record says what it was.
internal sealed class GstRegistrationRecordNames : IRecordNames
{
    private readonly CoreDbContext _context;

    private readonly string _registrations;

    private readonly string _letters;

    public GstRegistrationRecordNames(CoreDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        _context = context;
        _registrations = ChangeKeyOf<GstRegistration>(context);
        _letters = ChangeKeyOf<LetterOfUndertaking>(context);
        EntityTypes = new HashSet<string>(StringComparer.Ordinal) { _registrations, _letters };
    }

    public IReadOnlySet<string> EntityTypes { get; }

    public async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(string entityType, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ids);

        if (string.Equals(entityType, _registrations, StringComparison.Ordinal))
        {
            var registrationIds = ids.Select(GstRegistrationId.From).ToList();
            var registrations = await _context.GstRegistrations
                .AsNoTracking()
                .Where(r => registrationIds.Contains(r.Id))
                .Select(r => new { r.Id, r.Gstin })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            return registrations.ToDictionary(r => r.Id.Value, r => r.Gstin);
        }

        if (string.Equals(entityType, _letters, StringComparison.Ordinal))
        {
            var letterIds = ids.Select(LetterOfUndertakingId.From).ToList();
            var letters = await _context.LettersOfUndertaking
                .AsNoTracking()
                .Where(l => letterIds.Contains(l.Id))
                .Select(l => new { l.Id, l.FinancialYear })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            return letters.ToDictionary(l => l.Id.Value, l => l.FinancialYear.Label);
        }

        throw new ArgumentException($"{nameof(GstRegistrationRecordNames)} names {_registrations} and {_letters} only, not {entityType}.", nameof(entityType));
    }

    // The change keys are the ones the entity configurations declare, read from the model rather than written twice.
    private static string ChangeKeyOf<TEntity>(CoreDbContext context) =>
        context.Model.FindEntityType(typeof(TEntity)) is { } entityType && RecordedEntityTypes.KeyOf(entityType) is { } key
            ? key
            : throw new InvalidOperationException($"{nameof(CoreDbContext)} maps no change key for {typeof(TEntity).Name}.");
}

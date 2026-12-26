using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Persistence.UnitOfWork;
using Dewiride.Erp.BuildingBlocks.Persistence.Versioning;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Persistence;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Application.Commands.ChangeEngagement;

// An edit of a contract that changed since it was read is refused before its terms are checked against the contract as it is now, which
// would blame a box of the form for what somebody else changed. Its version becomes the original rowversion as well, so the save refuses
// it when the contract changes in between. The rates and milestones have no version of their own: marking the contract itself modified
// gives it a new version when only they change, so an edit made from the earlier ones is refused too.
internal sealed class ChangeEngagementHandler(CoreDbContext context, EngagementTermsCheck check) : ICommandHandler<ChangeEngagementCommand, Guid>
{
    private static readonly Error ChangedSinceRead = Error.Conflict(EfUnitOfWork.ConcurrencyConflictCode, "The contract changed since it was read; reload it and try again.");

    public async Task<Result<Guid>> HandleAsync(ChangeEngagementCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!RecordVersion.TryDecode(command.Version, out var version))
        {
            return EngagementErrors.VersionInvalid;
        }

        var client = ClientId.From(command.ClientId);
        if (!await context.Clients.AnyAsync(c => c.Id == client, cancellationToken).ConfigureAwait(false))
        {
            return ClientErrors.NotFound;
        }

        var id = EngagementId.From(command.Id);
        var engagement = await context.Engagements
            .WithRatesAndMilestones()
            .SingleOrDefaultAsync(e => e.ClientId == client && e.Id == id, cancellationToken)
            .ConfigureAwait(false);
        if (engagement is null)
        {
            return EngagementErrors.NotFound;
        }

        if (!engagement.RowVersion.AsSpan().SequenceEqual(version))
        {
            return ChangedSinceRead;
        }

        var terms = await check.CheckAsync(command.Engagement.ToEntry(), engagement.Currency, engagement, cancellationToken).ConfigureAwait(false);
        if (terms.IsFailure)
        {
            return terms.Error!;
        }

        var leftOut = engagement.Describe(terms.Value);
        if (leftOut.IsFailure)
        {
            return leftOut.Error!;
        }

        context.EngagementRates.RemoveRange(leftOut.Value.Rates);
        context.EngagementMilestones.RemoveRange(leftOut.Value.Milestones);

        var entry = context.Entry(engagement);
        entry.Property(e => e.RowVersion).OriginalValue = version;
        entry.Property(e => e.ModifiedAt).IsModified = true;

        return engagement.Id.Value;
    }
}

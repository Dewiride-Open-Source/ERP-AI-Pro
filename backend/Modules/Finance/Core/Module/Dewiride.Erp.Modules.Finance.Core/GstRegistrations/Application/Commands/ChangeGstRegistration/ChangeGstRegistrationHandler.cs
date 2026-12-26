using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Kernel.Time;
using Dewiride.Erp.BuildingBlocks.Persistence.Versioning;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Domain;
using Dewiride.Erp.Modules.Finance.Core.Persistence;
using Dewiride.Erp.Modules.Platform.ReferenceData.Contracts.IndianStates;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Application.Commands.ChangeGstRegistration;

internal sealed class ChangeGstRegistrationHandler(CoreDbContext context, IIndianStates states, TimeProvider timeProvider) : ICommandHandler<ChangeGstRegistrationCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(ChangeGstRegistrationCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!RecordVersion.TryDecode(command.Version, out var version))
        {
            return GstRegistrationErrors.VersionInvalid;
        }

        var registration = await context.GstRegistrations.SingleOrDefaultAsync(cancellationToken).ConfigureAwait(false);
        if (registration is null)
        {
            return GstRegistrationErrors.NotFound;
        }

        context.Entry(registration).Property(r => r.RowVersion).OriginalValue = version;
        var renumbered = registration.Renumber(command.Gstin);
        if (renumbered.IsFailure)
        {
            return renumbered.Error!;
        }

        if (await states.FindAsync(registration.StateCode, IndianStandardTime.Today(timeProvider), cancellationToken).ConfigureAwait(false) is null)
        {
            return GstRegistrationErrors.GstinStateUnknown;
        }

        return registration.Id.Value;
    }
}

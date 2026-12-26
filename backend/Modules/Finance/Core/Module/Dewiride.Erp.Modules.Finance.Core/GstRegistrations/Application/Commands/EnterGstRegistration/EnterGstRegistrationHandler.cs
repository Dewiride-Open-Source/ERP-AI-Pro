using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Kernel.Time;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Domain;
using Dewiride.Erp.Modules.Finance.Core.Persistence;
using Dewiride.Erp.Modules.Platform.ReferenceData.Contracts.IndianStates;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Application.Commands.EnterGstRegistration;

internal sealed class EnterGstRegistrationHandler(CoreDbContext context, IIndianStates states, TimeProvider timeProvider) : ICommandHandler<EnterGstRegistrationCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(EnterGstRegistrationCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (await context.GstRegistrations.AnyAsync(cancellationToken).ConfigureAwait(false))
        {
            return GstRegistrationConflicts.GstinEntered;
        }

        var entered = GstRegistration.Enter(command.Gstin);
        if (entered.IsFailure)
        {
            return entered.Error!;
        }

        if (await states.FindAsync(entered.Value.StateCode, IndianStandardTime.Today(timeProvider), cancellationToken).ConfigureAwait(false) is null)
        {
            return GstRegistrationErrors.GstinStateUnknown;
        }

        context.GstRegistrations.Add(entered.Value);

        return entered.Value.Id.Value;
    }
}

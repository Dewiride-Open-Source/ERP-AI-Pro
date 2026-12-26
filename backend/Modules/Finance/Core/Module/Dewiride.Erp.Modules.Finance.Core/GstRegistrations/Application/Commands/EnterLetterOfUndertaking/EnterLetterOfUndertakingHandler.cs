using System.Globalization;
using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Kernel.Time;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Domain;
using Dewiride.Erp.Modules.Finance.Core.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Application.Commands.EnterLetterOfUndertaking;

internal sealed class EnterLetterOfUndertakingHandler(CoreDbContext context, TimeProvider timeProvider) : ICommandHandler<EnterLetterOfUndertakingCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(EnterLetterOfUndertakingCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!FinancialYear.TryParse(command.FinancialYear, CultureInfo.InvariantCulture, out var year))
        {
            return LetterOfUndertakingErrors.YearInvalid;
        }

        if (!await context.GstRegistrations.AnyAsync(cancellationToken).ConfigureAwait(false))
        {
            return LetterOfUndertakingErrors.NoRegistration;
        }

        if (await context.LettersOfUndertaking.AnyAsync(letter => letter.FinancialYear == year, cancellationToken).ConfigureAwait(false))
        {
            return GstRegistrationConflicts.LetterEntered;
        }

        var entered = LetterOfUndertaking.Enter(GstRegistration.CompanyId, year, command.Number, FinancialYear.Current(timeProvider));
        if (entered.IsFailure)
        {
            return entered.Error!;
        }

        context.LettersOfUndertaking.Add(entered.Value);

        return entered.Value.Id.Value;
    }
}

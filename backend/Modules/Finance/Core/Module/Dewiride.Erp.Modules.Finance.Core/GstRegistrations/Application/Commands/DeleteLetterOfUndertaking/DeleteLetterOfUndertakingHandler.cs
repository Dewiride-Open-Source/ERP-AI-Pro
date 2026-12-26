using System.Globalization;
using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Kernel.Time;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Domain;
using Dewiride.Erp.Modules.Finance.Core.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Application.Commands.DeleteLetterOfUndertaking;

internal sealed class DeleteLetterOfUndertakingHandler(CoreDbContext context) : ICommandHandler<DeleteLetterOfUndertakingCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(DeleteLetterOfUndertakingCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!FinancialYear.TryParse(command.FinancialYear, CultureInfo.InvariantCulture, out var year))
        {
            return LetterOfUndertakingErrors.YearInvalid;
        }

        var letter = await context.LettersOfUndertaking.SingleOrDefaultAsync(l => l.FinancialYear == year, cancellationToken).ConfigureAwait(false);
        if (letter is null)
        {
            return LetterOfUndertakingErrors.NotFound;
        }

        context.LettersOfUndertaking.Remove(letter);

        return letter.Id.Value;
    }
}

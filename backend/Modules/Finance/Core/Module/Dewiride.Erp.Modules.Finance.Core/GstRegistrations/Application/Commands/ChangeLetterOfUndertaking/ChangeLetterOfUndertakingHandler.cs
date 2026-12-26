using System.Globalization;
using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Kernel.Time;
using Dewiride.Erp.BuildingBlocks.Persistence.Versioning;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Domain;
using Dewiride.Erp.Modules.Finance.Core.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Application.Commands.ChangeLetterOfUndertaking;

internal sealed class ChangeLetterOfUndertakingHandler(CoreDbContext context) : ICommandHandler<ChangeLetterOfUndertakingCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(ChangeLetterOfUndertakingCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!FinancialYear.TryParse(command.FinancialYear, CultureInfo.InvariantCulture, out var year))
        {
            return LetterOfUndertakingErrors.YearInvalid;
        }

        if (!RecordVersion.TryDecode(command.Version, out var version))
        {
            return LetterOfUndertakingErrors.VersionInvalid;
        }

        var letter = await context.LettersOfUndertaking.SingleOrDefaultAsync(l => l.FinancialYear == year, cancellationToken).ConfigureAwait(false);
        if (letter is null)
        {
            return LetterOfUndertakingErrors.NotFound;
        }

        context.Entry(letter).Property(l => l.RowVersion).OriginalValue = version;
        var renumbered = letter.Renumber(command.Number);

        return renumbered.IsFailure ? renumbered.Error! : letter.Id.Value;
    }
}

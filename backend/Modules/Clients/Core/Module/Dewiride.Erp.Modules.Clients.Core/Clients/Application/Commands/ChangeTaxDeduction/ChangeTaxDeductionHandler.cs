using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Persistence.Versioning;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application.Commands.ChangeTaxDeduction;

internal sealed class ChangeTaxDeductionHandler(CoreDbContext context) : ICommandHandler<ChangeTaxDeductionCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(ChangeTaxDeductionCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!RecordVersion.TryDecode(command.Version, out var version))
        {
            return ClientErrors.VersionInvalid;
        }

        var id = ClientId.From(command.Id);
        var client = await context.Clients.SingleOrDefaultAsync(c => c.Id == id, cancellationToken).ConfigureAwait(false);
        if (client is null)
        {
            return ClientErrors.NotFound;
        }

        context.Entry(client).Property(c => c.RowVersion).OriginalValue = version;
        var chosen = client.Withhold(ClientTaxDeductions.ToWithheldTax(command.TaxDeduction));

        return chosen.IsFailure ? chosen.Error! : client.Id.Value;
    }
}

using System.Globalization;
using System.Text.Json;
using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Modules.Clients.Core.Clients.Application.Imports;
using Dewiride.Erp.Modules.Clients.Core.Persistence;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application.Commands.ImportClients;

// The rows are checked again as they are saved, whatever a check said before, and under the lock of the GSTINs, so a client
// somebody adds at the same moment is either among the known ones or waits for the import to end.
internal sealed class ImportClientsHandler(CoreDbContext context, ClientImports imports) : ICommandHandler<ImportClientsCommand, ImportedClients>
{
    public async Task<Result<ImportedClients>> HandleAsync(ImportClientsCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!await GstinLock.TryAcquireAsync(context, cancellationToken).ConfigureAwait(false))
        {
            return GstinLock.Busy;
        }

        var check = await imports.CheckAsync(command.Clients, cancellationToken).ConfigureAwait(false);
        if (check.Problems.Count > 0)
        {
            return Error.Validation(
                "client.import-refused",
                "Some rows of the import cannot be added, so none of its clients was added.",
                check.Problems.GroupBy(Path, StringComparer.Ordinal).ToDictionary(path => path.Key, path => path.Select(problem => problem.Message).ToArray(), StringComparer.Ordinal));
        }

        context.Clients.AddRange(check.Added);

        return new ImportedClients(check.Added.Count, check.Known.Count);
    }

    private static string Path(ClientImportProblem problem) =>
        string.Create(CultureInfo.InvariantCulture, $"clients[{problem.Row}].{JsonNamingPolicy.CamelCase.ConvertName(problem.Member)}");
}

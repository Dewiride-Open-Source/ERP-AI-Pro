using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Modules.Clients.Core.Clients.Application.Imports;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application.Queries.CheckClientImport;

internal sealed class CheckClientImportHandler(ClientImports imports) : IQueryHandler<CheckClientImportQuery, ClientImportCheck>
{
    public async Task<Result<ClientImportCheck>> HandleAsync(CheckClientImportQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        return await imports.CheckAsync(query.Clients, cancellationToken).ConfigureAwait(false);
    }
}

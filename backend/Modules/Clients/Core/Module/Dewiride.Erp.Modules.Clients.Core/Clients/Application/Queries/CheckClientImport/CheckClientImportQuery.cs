using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.Modules.Clients.Core.Clients.Application.Imports;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application.Queries.CheckClientImport;

internal sealed record CheckClientImportQuery(IReadOnlyList<NewClient> Clients) : IQuery<ClientImportCheck>;

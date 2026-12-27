using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application.Imports;

internal sealed record ClientImportCheck(
    IReadOnlyList<Client> Added,
    IReadOnlyList<KnownClient> Known,
    IReadOnlyList<ClientImportProblem> Problems);

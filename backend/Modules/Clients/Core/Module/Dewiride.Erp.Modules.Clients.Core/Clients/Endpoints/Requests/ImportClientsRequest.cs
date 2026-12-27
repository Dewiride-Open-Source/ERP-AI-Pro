using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Dewiride.Erp.Modules.Clients.Core.Clients.Application;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Endpoints.Requests;

public sealed record ImportClientsRequest(
    [property: Description("The clients of the file, one for each row and in its order, at most 500; added all together or not at all.")]
    [property: Required]
    [property: Length(1, ClientLimits.MaxImportedClients)]
    IReadOnlyList<CreateClientRequest>? Clients);

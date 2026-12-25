using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Dewiride.Erp.Modules.Clients.Core.Clients.Application;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Clients;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Endpoints.Requests;

public sealed record ChangeClientStatusRequest(
    [property: Description("Status the client takes: active, or inactive for one the company does no more work for.")]
    [property: EnumDataType(typeof(ClientStatus))]
    ClientStatus Status,
    [property: Description("Version of the client the change was made from, as the API last returned it.")]
    [property: Required]
    [property: StringLength(ClientLimits.VersionMaxLength)]
    string? Version);

using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Clients;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application;

internal static class ClientKinds
{
    public static RecipientKind ToRecipientKind(ClientKind kind) => kind switch
    {
        ClientKind.Registered => RecipientKind.Registered,
        ClientKind.Unregistered => RecipientKind.Unregistered,
        ClientKind.SpecialEconomicZone => RecipientKind.SpecialEconomicZone,
        ClientKind.Overseas => RecipientKind.Overseas,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    public static ClientKind ToClientKind(RecipientKind kind) => kind switch
    {
        RecipientKind.Registered => ClientKind.Registered,
        RecipientKind.Unregistered => ClientKind.Unregistered,
        RecipientKind.SpecialEconomicZone => ClientKind.SpecialEconomicZone,
        RecipientKind.Overseas => ClientKind.Overseas,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };
}

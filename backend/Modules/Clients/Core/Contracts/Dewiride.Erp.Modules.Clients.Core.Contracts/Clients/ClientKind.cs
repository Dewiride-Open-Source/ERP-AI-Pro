namespace Dewiride.Erp.Modules.Clients.Core.Contracts.Clients;

// How GST treats a supply to the client: a business in India registered under GST, anyone else in India, a unit or a
// developer of a Special Economic Zone, supplies to whom for authorised operations are zero-rated (IGST Act section 16(1)(b)),
// or anyone outside India.
public enum ClientKind
{
    Registered = 1,
    Unregistered = 2,
    SpecialEconomicZone = 3,
    Overseas = 4,
}

namespace Dewiride.Erp.Modules.Clients.Core.Contacts.Domain;

internal sealed record ContactEntry(string? Name, string? JobTitle, IReadOnlyList<ContactTopic> ContactFor, string? WorkEmail, string? PhoneNumber);

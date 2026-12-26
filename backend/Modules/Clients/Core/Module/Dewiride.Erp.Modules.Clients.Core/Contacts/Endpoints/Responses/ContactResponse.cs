using Dewiride.Erp.Modules.Clients.Core.Contracts.Contacts;

namespace Dewiride.Erp.Modules.Clients.Core.Contacts.Endpoints.Responses;

/// <summary>A person the company reaches at a client.</summary>
/// <param name="Id">Identifier of the contact.</param>
/// <param name="Name">Name of the person.</param>
/// <param name="JobTitle">Job title of the person at the client; null when none is recorded.</param>
/// <param name="ContactFor">What the company turns to the person for, of invoices, work and agreements in that order; empty for a general contact.</param>
/// <param name="WorkEmail">Work email of the person; null when none is recorded.</param>
/// <param name="PhoneNumber">Phone number in international form, + and its country code first; null when none is recorded.</param>
/// <param name="Version">Version of the contact, which a change names to be refused when the contact changed since.</param>
internal sealed record ContactResponse(
    Guid Id,
    string Name,
    string? JobTitle,
    IReadOnlyList<ContactPurpose> ContactFor,
    string? WorkEmail,
    string? PhoneNumber,
    string Version);

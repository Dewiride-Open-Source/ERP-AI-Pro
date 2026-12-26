namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Contacts.Endpoints;

// What a caller sends of a contact: complete, with an email no other test uses.
internal sealed record ContactBody
{
    public string? Name { get; init; } = "Priya Nair";

    public string? JobTitle { get; init; } = "Head of Finance";

    public IReadOnlyList<string>? ContactFor { get; init; } = ["invoices"];

    public string? WorkEmail { get; init; } = UniqueEmail();

    public string? PhoneNumber { get; init; } = "+919876543210";

    public static string UniqueEmail() => $"contact.{Guid.CreateVersion7():N}@example.com";
}

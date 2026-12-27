namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;

// What a caller sends of a client: complete for its kind, under a name and a GSTIN no other test uses. A GSTIN is the State code
// followed by 13 letters or digits, here the random end of a new id.
internal sealed record ClientBody
{
    private const int GstinCharactersAfterTheState = 13;

    public required string Kind { get; init; }

    public string? Gstin { get; init; }

    public string? LegalName { get; init; } = UniqueName("Client");

    public string? TradeName { get; init; }

    public string? AddressLine1 { get; init; } = "12 Station Road";

    public string? AddressLine2 { get; init; }

    public string? City { get; init; } = "Pune";

    public string? StateCode { get; init; }

    public string? PostalCode { get; init; } = "411001";

    public string? CountryCode { get; init; }

    public string? InvoiceEmail { get; init; }

    public string? PhoneNumber { get; init; }

    public string? Currency { get; init; }

    public int? PaymentDays { get; init; } = 30;

    public string? Tan { get; init; }

    public string? TaxDeduction { get; init; }

    public static ClientBody Registered(string stateCode = "27") => new() { Kind = "registered", Gstin = UniqueGstin(stateCode) };

    public static ClientBody SpecialEconomicZone() => new() { Kind = "specialEconomicZone", Gstin = UniqueGstin("27") };

    public static ClientBody Unregistered() => new() { Kind = "unregistered", StateCode = "27" };

    public static ClientBody Overseas() => new() { Kind = "overseas", City = "New York", PostalCode = null, CountryCode = "US", Currency = "USD" };

    public static ClientBody Of(string kind) =>
        kind switch
        {
            "registered" => Registered(),
            "specialEconomicZone" => SpecialEconomicZone(),
            "unregistered" => Unregistered(),
            "overseas" => Overseas(),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "No client is of this kind."),
        };

    public static string UniqueName(string prefix) => $"{prefix} {Guid.CreateVersion7():N}";

    public static string UniqueGstin(string stateCode) => stateCode + Guid.CreateVersion7().ToString("N")[^GstinCharactersAfterTheState..].ToUpperInvariant();
}

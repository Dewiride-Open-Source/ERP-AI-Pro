using Dewiride.Erp.BuildingBlocks.Kernel.Contact;
using Dewiride.Erp.BuildingBlocks.Kernel.Monetary;
using Dewiride.Erp.BuildingBlocks.Kernel.Taxation;
using Dewiride.Erp.BuildingBlocks.Persistence.Versioning;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application;

internal static class ClientLimits
{
    public const int NameMaxLength = ClientProfile.NameMaxLength;

    public const int AddressLineMaxLength = ClientProfile.AddressLineMaxLength;

    public const int CityMaxLength = ClientProfile.CityMaxLength;

    public const int StateCodeLength = Gstins.StateCodeLength;

    public const int CountryCodeLength = ClientProfile.CountryCodeLength;

    public const int PostalCodeMaxLength = ClientProfile.PostalCodeMaxLength;

    public const int EmailMaxLength = EmailAddresses.MaxLength;

    public const int CurrencyLength = Currency.CodeLength;

    public const int MaxPaymentDays = ClientProfile.MaxPaymentDays;

    public const int VersionMaxLength = RecordVersion.InputMaxLength;

    public const int MaxImportedClients = 500;

    // A number may be typed in groups, with spaces, hyphens and brackets between them.
    public const int NumberInputMaxLength = 32;
}

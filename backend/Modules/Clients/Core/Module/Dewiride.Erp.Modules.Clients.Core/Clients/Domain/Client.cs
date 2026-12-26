using Dewiride.Erp.BuildingBlocks.Kernel.Domain;
using Dewiride.Erp.BuildingBlocks.Kernel.Monetary;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Domain;

// Whoever the company invoices, one record per GSTIN: a company registered in two States is two clients, because each
// registration is a recipient of its own. Clients are master data, so deleting one soft-deletes it.
internal sealed class Client : AggregateRoot<ClientId>, IAuditable, ISoftDeletable, IVersioned
{
    private Client(ClientId id)
        : base(id)
    {
    }

    public RecipientKind Kind { get; private set; }

    public string? Gstin { get; private set; }

    public string LegalName { get; private set; } = string.Empty;

    public string? TradeName { get; private set; }

    public string AddressLine1 { get; private set; } = string.Empty;

    public string? AddressLine2 { get; private set; }

    public string City { get; private set; } = string.Empty;

    public string? StateCode { get; private set; }

    public string? PostalCode { get; private set; }

    public string CountryCode { get; private set; } = string.Empty;

    public string? InvoiceEmail { get; private set; }

    public string? PhoneNumber { get; private set; }

    public Currency Currency { get; private set; }

    public int PaymentDays { get; private set; }

    public string? Tan { get; private set; }

    public WithheldTax? TaxDeduction { get; private set; }

    public ActivityStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public Guid CreatedBy { get; private set; }

    public DateTimeOffset? ModifiedAt { get; private set; }

    public Guid? ModifiedBy { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset? DeletedAt { get; private set; }

    public Guid? DeletedBy { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public static Client Create(ClientProfile profile)
    {
        var client = new Client(ClientId.Create()) { Status = ActivityStatus.Active };
        client.Describe(profile);

        return client;
    }

    public void Describe(ClientProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        Kind = profile.Kind;
        Gstin = profile.Gstin;
        LegalName = profile.LegalName;
        TradeName = profile.TradeName;
        AddressLine1 = profile.AddressLine1;
        AddressLine2 = profile.AddressLine2;
        City = profile.City;
        StateCode = profile.StateCode;
        PostalCode = profile.PostalCode;
        CountryCode = profile.CountryCode;
        InvoiceEmail = profile.InvoiceEmail;
        PhoneNumber = profile.PhoneNumber;
        Currency = profile.Currency;
        PaymentDays = profile.PaymentDays;
        Tan = profile.Tan;
        if (Kind == RecipientKind.Overseas)
        {
            TaxDeduction = null;
        }
    }

    public Result Withhold(WithheldTax withheld)
    {
        if (Kind == RecipientKind.Overseas)
        {
            return ClientErrors.TaxDeductionNotOfKind;
        }

        TaxDeduction = withheld;

        return Result.Success();
    }

    public void MakeActive() => Status = ActivityStatus.Active;

    public void MakeInactive() => Status = ActivityStatus.Inactive;
}

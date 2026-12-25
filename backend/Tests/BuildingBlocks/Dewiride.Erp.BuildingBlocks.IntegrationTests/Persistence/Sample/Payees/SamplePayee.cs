using Dewiride.Erp.BuildingBlocks.Kernel.Domain;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Persistence.Sample.Payees;

// Holds the numbers that identify a person and an account, as a product record that keeps them will.
public sealed class SamplePayee : AggregateRoot<SamplePayeeId>, IAuditable
{
    public const int NameMaxLength = 100;

    public const int PanMaxLength = 10;

    public const int AccountNumberMaxLength = 34;

    private SamplePayee(SamplePayeeId id)
        : base(id)
    {
    }

    public SamplePayee(SamplePayeeId id, string name, string? pan, string? accountNumber)
        : base(id)
    {
        Name = name;
        Pan = pan;
        AccountNumber = accountNumber;
    }

    public string Name { get; private set; } = string.Empty;

    public string? Pan { get; private set; }

    public string? AccountNumber { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public Guid CreatedBy { get; private set; }

    public DateTimeOffset? ModifiedAt { get; private set; }

    public Guid? ModifiedBy { get; private set; }

    public void Rename(string name) => Name = name;

    public void PayInto(string? accountNumber) => AccountNumber = accountNumber;
}

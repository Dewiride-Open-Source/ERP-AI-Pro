namespace Dewiride.Erp.BuildingBlocks.Email.Domain;

public sealed record EmailRecipient(string Name, string Address)
{
    public const int AddressMaxLength = 254;
}

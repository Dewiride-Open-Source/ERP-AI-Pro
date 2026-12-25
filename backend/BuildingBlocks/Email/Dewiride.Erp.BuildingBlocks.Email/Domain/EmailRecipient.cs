using Dewiride.Erp.BuildingBlocks.Kernel.Contact;

namespace Dewiride.Erp.BuildingBlocks.Email.Domain;

public sealed record EmailRecipient(string Name, string Address)
{
    public const int AddressMaxLength = EmailAddresses.MaxLength;
}

using Dewiride.Erp.BuildingBlocks.Kernel.Contact;
using Dewiride.Erp.BuildingBlocks.Persistence.Versioning;
using Dewiride.Erp.Modules.Clients.Core.Clients.Application;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Domain;

namespace Dewiride.Erp.Modules.Clients.Core.Contacts.Application;

internal static class ContactLimits
{
    public const int NameMaxLength = ContactProfile.NameMaxLength;

    public const int JobTitleMaxLength = ContactProfile.JobTitleMaxLength;

    public const int PurposesMaxCount = 3;

    public const int EmailMaxLength = EmailAddresses.MaxLength;

    public const int NumberInputMaxLength = ClientLimits.NumberInputMaxLength;

    public const int VersionMaxLength = RecordVersion.InputMaxLength;
}

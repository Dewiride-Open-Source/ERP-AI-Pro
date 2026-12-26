using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Persistence.Versioning;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Domain;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.Contacts.Application.Commands.ChangeContact;

// The version the edit was made from becomes the original rowversion, so saving refuses an edit of a contact that changed since
// it was read.
internal sealed class ChangeContactHandler(CoreDbContext context, ContactProfiles profiles) : ICommandHandler<ChangeContactCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(ChangeContactCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!RecordVersion.TryDecode(command.Version, out var version))
        {
            return ContactErrors.VersionInvalid;
        }

        var client = ClientId.From(command.ClientId);
        if (!await context.Clients.AnyAsync(c => c.Id == client, cancellationToken).ConfigureAwait(false))
        {
            return ClientErrors.NotFound;
        }

        var id = ContactId.From(command.Id);
        var contact = await context.Contacts.SingleOrDefaultAsync(c => c.ClientId == client && c.Id == id, cancellationToken).ConfigureAwait(false);
        if (contact is null)
        {
            return ContactErrors.NotFound;
        }

        var profile = await profiles.CheckAsync(command.Contact.ToEntry(), client, id, cancellationToken).ConfigureAwait(false);
        if (profile.IsFailure)
        {
            return profile.Error!;
        }

        context.Entry(contact).Property(c => c.RowVersion).OriginalValue = version;
        contact.Describe(profile.Value);

        return contact.Id.Value;
    }
}

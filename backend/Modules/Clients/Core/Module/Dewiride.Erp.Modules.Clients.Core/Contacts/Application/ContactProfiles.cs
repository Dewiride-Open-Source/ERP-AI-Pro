using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Domain;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.Contacts.Application;

// What a contact's own rules cannot see: that no other contact of the client has its email. The database compares emails
// without their case, as mail servers do.
internal sealed class ContactProfiles(CoreDbContext context)
{
    public async Task<Result<ContactProfile>> CheckAsync(ContactEntry entry, ClientId client, ContactId? changing, CancellationToken cancellationToken)
    {
        var read = ContactProfile.From(entry);
        if (read.IsFailure || read.Value.WorkEmail is not { } workEmail)
        {
            return read;
        }

        if (!await ContactEmailLock.TryAcquireAsync(context, client, cancellationToken).ConfigureAwait(false))
        {
            return ContactEmailLock.Busy;
        }

        var self = changing ?? default;
        var holder = await context.Contacts
            .Where(c => c.ClientId == client && c.WorkEmail == workEmail && c.Id != self)
            .Select(c => c.Name)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return holder is null ? read : ContactErrors.WorkEmailTaken(holder);
    }
}

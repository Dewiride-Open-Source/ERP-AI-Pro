using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Domain;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.Contacts.Application.Commands.DeleteContact;

internal sealed class DeleteContactHandler(CoreDbContext context) : ICommandHandler<DeleteContactCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(DeleteContactCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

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

        context.Contacts.Remove(contact);

        return contact.Id.Value;
    }
}

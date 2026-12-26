using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Domain;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.Contacts.Application.Commands.CreateContact;

internal sealed class CreateContactHandler(CoreDbContext context, ContactProfiles profiles) : ICommandHandler<CreateContactCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(CreateContactCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var client = ClientId.From(command.ClientId);
        if (!await context.Clients.AnyAsync(c => c.Id == client, cancellationToken).ConfigureAwait(false))
        {
            return ClientErrors.NotFound;
        }

        var profile = await profiles.CheckAsync(command.Contact.ToEntry(), client, changing: null, cancellationToken).ConfigureAwait(false);
        if (profile.IsFailure)
        {
            return profile.Error!;
        }

        var contact = Contact.Create(client, profile.Value);
        context.Contacts.Add(contact);

        return contact.Id.Value;
    }
}

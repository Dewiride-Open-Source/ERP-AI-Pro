using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Domain;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.Contacts.Application.Queries.GetContact;

internal sealed class GetContactHandler(CoreDbContext context) : IQueryHandler<GetContactQuery, ContactDetails>
{
    public async Task<Result<ContactDetails>> HandleAsync(GetContactQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var client = ClientId.From(query.ClientId);
        if (!await context.Clients.AnyAsync(c => c.Id == client, cancellationToken).ConfigureAwait(false))
        {
            return ClientErrors.NotFound;
        }

        var id = ContactId.From(query.Id);
        var contact = await context.Contacts
            .AsNoTracking()
            .SingleOrDefaultAsync(c => c.ClientId == client && c.Id == id, cancellationToken)
            .ConfigureAwait(false);

        return contact is null ? ContactErrors.NotFound : ContactDetails.From(contact);
    }
}

using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;
using Dewiride.Erp.BuildingBlocks.Endpoints.Authorization;
using Dewiride.Erp.BuildingBlocks.Endpoints.Paging;
using Dewiride.Erp.BuildingBlocks.Endpoints.Results;
using Dewiride.Erp.BuildingBlocks.Idempotency.Http;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Application;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Application.Commands.ChangeContact;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Application.Commands.CreateContact;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Application.Commands.DeleteContact;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Application.Queries.GetContact;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Application.Queries.ListContacts;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Endpoints.Requests;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Endpoints.Responses;
using Dewiride.Erp.Modules.Clients.Core.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace Dewiride.Erp.Modules.Clients.Core.Contacts.Endpoints;

// The contacts are part of what the company keeps of a client, so whoever reads or changes the client reads or changes them.
internal static class ContactEndpoints
{
    public const string GetRouteName = "Clients.Core.GetContact";

    public static void Map(RouteGroupBuilder group)
    {
        var routes = group.MapGroup("/clients/{id:guid}/contacts");

        routes.MapGet("/", ListAsync)
            .WithName("Clients.Core.ListContacts")
            .WithSummary("Lists the contacts of a client, by name unless the caller sorts them.")
            .RequirePermission(CorePermissions.ReadClients);

        routes.MapGet("/{contactId:guid}", GetAsync)
            .WithName(GetRouteName)
            .WithSummary("Describes one contact of a client.")
            .RequirePermission(CorePermissions.ReadClients);

        routes.MapPost("/", CreateAsync)
            .WithName("Clients.Core.CreateContact")
            .WithSummary("Adds a contact to a client.")
            .RequirePermission(CorePermissions.ChangeClients)
            .RequireIdempotencyKey()
            .ProducesProblem(StatusCodes.Status409Conflict);

        routes.MapPut("/{contactId:guid}", ChangeAsync)
            .WithName("Clients.Core.ChangeContact")
            .WithSummary("Replaces the details of a contact of a client.")
            .RequirePermission(CorePermissions.ChangeClients)
            .ProducesProblem(StatusCodes.Status409Conflict);

        routes.MapDelete("/{contactId:guid}", DeleteAsync)
            .WithName("Clients.Core.DeleteContact")
            .WithSummary("Deletes a contact of a client; its email can then be recorded again.")
            .RequirePermission(CorePermissions.ChangeClients)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static ContactResponse ToResponse(ContactDetails details) =>
        new(details.Id, details.Name, details.JobTitle, details.ContactFor, details.WorkEmail, details.PhoneNumber, details.Version);

    private static async Task<Results<Ok<PagedResponse<ContactResponse>>, ProblemHttpResult>> ListAsync(
        Guid id,
        [AsParameters] PagingParameters paging,
        IQueryHandler<ListContactsQuery, PagedResult<ContactDetails>> handler,
        CancellationToken cancellationToken)
    {
        var request = paging.ToListRequest();
        if (request.IsFailure)
        {
            return request.Error!.ToProblem();
        }

        var result = await handler.HandleAsync(new ListContactsQuery(id, request.Value), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(result.Value.ToResponse(ToResponse)) : result.Error!.ToProblem();
    }

    private static Task<Results<Ok<ContactResponse>, ProblemHttpResult>> GetAsync(
        Guid id,
        Guid contactId,
        IQueryHandler<GetContactQuery, ContactDetails> handler,
        CancellationToken cancellationToken) =>
        ReadAsync(handler, id, contactId, cancellationToken);

    private static async Task<Results<Created<ContactResponse>, ProblemHttpResult>> CreateAsync(
        Guid id,
        CreateContactRequest request,
        ICommandHandler<CreateContactCommand, Guid> handler,
        IQueryHandler<GetContactQuery, ContactDetails> records,
        LinkGenerator links,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var input = new ContactInput(request.Name, request.JobTitle, request.ContactFor ?? [], request.WorkEmail, request.PhoneNumber);
        var created = await handler.HandleAsync(new CreateContactCommand(id, input), cancellationToken);
        if (created.IsFailure)
        {
            return created.Error!.ToProblem();
        }

        var saved = await records.HandleAsync(new GetContactQuery(id, created.Value), cancellationToken);
        if (saved.IsFailure)
        {
            return saved.Error!.ToProblem();
        }

        var location = links.GetPathByName(httpContext, GetRouteName, new { id, contactId = created.Value })
            ?? throw new InvalidOperationException($"No endpoint is named '{GetRouteName}'.");

        return TypedResults.Created(location, ToResponse(saved.Value));
    }

    private static async Task<Results<Ok<ContactResponse>, ProblemHttpResult>> ChangeAsync(
        Guid id,
        Guid contactId,
        ChangeContactRequest request,
        ICommandHandler<ChangeContactCommand, Guid> handler,
        IQueryHandler<GetContactQuery, ContactDetails> records,
        CancellationToken cancellationToken)
    {
        var input = new ContactInput(request.Name, request.JobTitle, request.ContactFor ?? [], request.WorkEmail, request.PhoneNumber);
        var changed = await handler.HandleAsync(new ChangeContactCommand(id, contactId, input, request.Version!), cancellationToken);

        return changed.IsFailure ? changed.Error!.ToProblem() : await ReadAsync(records, id, changed.Value, cancellationToken);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        Guid id,
        Guid contactId,
        ICommandHandler<DeleteContactCommand, Guid> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new DeleteContactCommand(id, contactId), cancellationToken);

        return result.IsSuccess ? TypedResults.NoContent() : result.Error!.ToProblem();
    }

    private static async Task<Results<Ok<ContactResponse>, ProblemHttpResult>> ReadAsync(
        IQueryHandler<GetContactQuery, ContactDetails> records,
        Guid id,
        Guid contactId,
        CancellationToken cancellationToken)
    {
        var result = await records.HandleAsync(new GetContactQuery(id, contactId), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(ToResponse(result.Value)) : result.Error!.ToProblem();
    }
}

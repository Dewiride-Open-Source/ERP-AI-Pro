using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;
using Dewiride.Erp.BuildingBlocks.Endpoints.Authorization;
using Dewiride.Erp.BuildingBlocks.Endpoints.Paging;
using Dewiride.Erp.BuildingBlocks.Endpoints.Results;
using Dewiride.Erp.BuildingBlocks.Idempotency.Http;
using Dewiride.Erp.Modules.Clients.Core.Clients.Application;
using Dewiride.Erp.Modules.Clients.Core.Clients.Application.Commands.ChangeClient;
using Dewiride.Erp.Modules.Clients.Core.Clients.Application.Commands.ChangeClientStatus;
using Dewiride.Erp.Modules.Clients.Core.Clients.Application.Commands.ChangeTaxDeduction;
using Dewiride.Erp.Modules.Clients.Core.Clients.Application.Commands.CreateClient;
using Dewiride.Erp.Modules.Clients.Core.Clients.Application.Commands.DeleteClient;
using Dewiride.Erp.Modules.Clients.Core.Clients.Application.Queries.GetClient;
using Dewiride.Erp.Modules.Clients.Core.Clients.Application.Queries.ListClients;
using Dewiride.Erp.Modules.Clients.Core.Clients.Endpoints.Requests;
using Dewiride.Erp.Modules.Clients.Core.Clients.Endpoints.Responses;
using Dewiride.Erp.Modules.Clients.Core.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Endpoints;

// A change answers the client as it was saved, read again, so its version is the one to change next.
internal static class ClientEndpoints
{
    public const string GetRouteName = "Clients.Core.GetClient";

    public static void Map(RouteGroupBuilder group)
    {
        var routes = group.MapGroup("/clients");

        routes.MapGet("/", ListAsync)
            .WithName("Clients.Core.ListClients")
            .WithSummary("Lists the clients, by legal name unless the caller sorts them.")
            .RequirePermission(CorePermissions.ReadClients);

        routes.MapGet("/{id:guid}", GetAsync)
            .WithName(GetRouteName)
            .WithSummary("Describes one client.")
            .RequirePermission(CorePermissions.ReadClients);

        routes.MapPost("/", CreateAsync)
            .WithName("Clients.Core.CreateClient")
            .WithSummary("Adds one client, active from the start.")
            .RequirePermission(CorePermissions.CreateClients)
            .RequireIdempotencyKey()
            .ProducesProblem(StatusCodes.Status409Conflict);

        routes.MapPut("/{id:guid}", ChangeAsync)
            .WithName("Clients.Core.ChangeClient")
            .WithSummary("Replaces the details of a client.")
            .RequirePermission(CorePermissions.ChangeClients)
            .ProducesProblem(StatusCodes.Status409Conflict);

        routes.MapPut("/{id:guid}/status", ChangeStatusAsync)
            .WithName("Clients.Core.ChangeClientStatus")
            .WithSummary("Makes a client inactive, or active again.")
            .RequirePermission(CorePermissions.ChangeClients)
            .ProducesProblem(StatusCodes.Status409Conflict);

        routes.MapPut("/{id:guid}/tax-deduction", ChangeTaxDeductionAsync)
            .WithName("Clients.Core.ChangeTaxDeduction")
            .WithSummary("Chooses what a client in India deducts tax for when it pays the company.")
            .RequirePermission(CorePermissions.ChangeClients)
            .ProducesProblem(StatusCodes.Status409Conflict);

        routes.MapDelete("/{id:guid}", DeleteAsync)
            .WithName("Clients.Core.DeleteClient")
            .WithSummary("Deletes a client added by mistake; its GSTIN can then be recorded again.")
            .RequirePermission(CorePermissions.ChangeClients)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    public static NewClient ToNewClient(CreateClientRequest request)
    {
        var details = new ClientInput(
            request.Kind,
            request.Gstin,
            request.LegalName,
            request.TradeName,
            request.AddressLine1,
            request.AddressLine2,
            request.City,
            request.StateCode,
            request.PostalCode,
            request.CountryCode,
            request.InvoiceEmail,
            request.PhoneNumber,
            request.Currency,
            request.PaymentDays!.Value,
            request.Tan);

        return new NewClient(details, request.TaxDeduction);
    }

    private static ClientResponse ToResponse(ClientDetails details) =>
        new(
            details.Id,
            details.Kind,
            details.Gstin,
            details.LegalName,
            details.TradeName,
            details.AddressLine1,
            details.AddressLine2,
            details.City,
            details.StateCode,
            details.StateName,
            details.PostalCode,
            details.CountryCode,
            details.CountryName,
            details.InvoiceEmail,
            details.PhoneNumber,
            details.Currency.Code,
            details.PaymentDays,
            details.Tan,
            details.TaxDeduction,
            details.Status,
            details.Version);

    private static ClientInput InputOf(ChangeClientRequest request) =>
        new(
            request.Kind,
            request.Gstin,
            request.LegalName,
            request.TradeName,
            request.AddressLine1,
            request.AddressLine2,
            request.City,
            request.StateCode,
            request.PostalCode,
            request.CountryCode,
            request.InvoiceEmail,
            request.PhoneNumber,
            request.Currency,
            request.PaymentDays!.Value,
            request.Tan);

    private static async Task<Results<Ok<PagedResponse<ClientResponse>>, ProblemHttpResult>> ListAsync(
        [AsParameters] PagingParameters paging,
        IQueryHandler<ListClientsQuery, PagedResult<ClientDetails>> handler,
        CancellationToken cancellationToken)
    {
        var request = paging.ToListRequest();
        if (request.IsFailure)
        {
            return request.Error!.ToProblem();
        }

        var result = await handler.HandleAsync(new ListClientsQuery(request.Value), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(result.Value.ToResponse(ToResponse)) : result.Error!.ToProblem();
    }

    private static Task<Results<Ok<ClientResponse>, ProblemHttpResult>> GetAsync(
        Guid id,
        IQueryHandler<GetClientQuery, ClientDetails> handler,
        CancellationToken cancellationToken) =>
        ReadAsync(handler, id, cancellationToken);

    private static async Task<Results<Created<ClientResponse>, ProblemHttpResult>> CreateAsync(
        CreateClientRequest request,
        ICommandHandler<CreateClientCommand, Guid> handler,
        IQueryHandler<GetClientQuery, ClientDetails> records,
        LinkGenerator links,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var created = await handler.HandleAsync(new CreateClientCommand(ToNewClient(request)), cancellationToken);
        if (created.IsFailure)
        {
            return created.Error!.ToProblem();
        }

        var saved = await records.HandleAsync(new GetClientQuery(created.Value), cancellationToken);
        if (saved.IsFailure)
        {
            return saved.Error!.ToProblem();
        }

        var location = links.GetPathByName(httpContext, GetRouteName, new { id = created.Value })
            ?? throw new InvalidOperationException($"No endpoint is named '{GetRouteName}'.");

        return TypedResults.Created(location, ToResponse(saved.Value));
    }

    private static async Task<Results<Ok<ClientResponse>, ProblemHttpResult>> ChangeAsync(
        Guid id,
        ChangeClientRequest request,
        ICommandHandler<ChangeClientCommand, Guid> handler,
        IQueryHandler<GetClientQuery, ClientDetails> records,
        CancellationToken cancellationToken)
    {
        var changed = await handler.HandleAsync(new ChangeClientCommand(id, InputOf(request), request.Version!), cancellationToken);

        return changed.IsFailure ? changed.Error!.ToProblem() : await ReadAsync(records, changed.Value, cancellationToken);
    }

    private static async Task<Results<Ok<ClientResponse>, ProblemHttpResult>> ChangeStatusAsync(
        Guid id,
        ChangeClientStatusRequest request,
        ICommandHandler<ChangeClientStatusCommand, Guid> handler,
        IQueryHandler<GetClientQuery, ClientDetails> records,
        CancellationToken cancellationToken)
    {
        var changed = await handler.HandleAsync(new ChangeClientStatusCommand(id, request.Status, request.Version!), cancellationToken);

        return changed.IsFailure ? changed.Error!.ToProblem() : await ReadAsync(records, changed.Value, cancellationToken);
    }

    private static async Task<Results<Ok<ClientResponse>, ProblemHttpResult>> ChangeTaxDeductionAsync(
        Guid id,
        ChangeTaxDeductionRequest request,
        ICommandHandler<ChangeTaxDeductionCommand, Guid> handler,
        IQueryHandler<GetClientQuery, ClientDetails> records,
        CancellationToken cancellationToken)
    {
        var changed = await handler.HandleAsync(new ChangeTaxDeductionCommand(id, request.TaxDeduction, request.Version!), cancellationToken);

        return changed.IsFailure ? changed.Error!.ToProblem() : await ReadAsync(records, changed.Value, cancellationToken);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        Guid id,
        ICommandHandler<DeleteClientCommand, Guid> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new DeleteClientCommand(id), cancellationToken);

        return result.IsSuccess ? TypedResults.NoContent() : result.Error!.ToProblem();
    }

    private static async Task<Results<Ok<ClientResponse>, ProblemHttpResult>> ReadAsync(
        IQueryHandler<GetClientQuery, ClientDetails> records,
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await records.HandleAsync(new GetClientQuery(id), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(ToResponse(result.Value)) : result.Error!.ToProblem();
    }
}

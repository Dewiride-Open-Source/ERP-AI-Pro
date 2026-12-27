using System.Text.Json;
using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Endpoints.Authorization;
using Dewiride.Erp.BuildingBlocks.Endpoints.Imports;
using Dewiride.Erp.BuildingBlocks.Endpoints.Results;
using Dewiride.Erp.BuildingBlocks.Idempotency.Http;
using Dewiride.Erp.Modules.Clients.Core.Clients.Application;
using Dewiride.Erp.Modules.Clients.Core.Clients.Application.Commands.ImportClients;
using Dewiride.Erp.Modules.Clients.Core.Clients.Application.Imports;
using Dewiride.Erp.Modules.Clients.Core.Clients.Application.Queries.CheckClientImport;
using Dewiride.Erp.Modules.Clients.Core.Clients.Endpoints.Requests;
using Dewiride.Erp.Modules.Clients.Core.Clients.Endpoints.Responses;
using Dewiride.Erp.Modules.Clients.Core.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Endpoints;

// The check answers a POST because its rows do not fit into an address; it stores nothing, so it needs no idempotency key.
internal static class ClientImportEndpoints
{
    private const string RowsMember = "clients";

    public static void Map(RouteGroupBuilder group)
    {
        var routes = group.MapGroup("/clients/imports");

        routes.MapPost("/", ImportAsync)
            .WithName("Clients.Core.ImportClients")
            .WithSummary("Adds the clients of a file all together, leaving alone those whose GSTIN a client has already, or none of them when a row cannot be added.")
            .RequirePermission(CorePermissions.CreateClients)
            .RequireIdempotencyKey()
            .DisableValidation()
            .ProducesProblem(StatusCodes.Status409Conflict);

        routes.MapPost("/check", CheckAsync)
            .WithName("Clients.Core.CheckClientImport")
            .WithSummary("Says what an import would do with each row of a file, and stores nothing.")
            .RequirePermission(CorePermissions.CreateClients)
            .DisableValidation();
    }

    private static async Task<Results<Ok<ImportedClientsResponse>, ProblemHttpResult>> ImportAsync(
        ImportClientsRequest request,
        ICommandHandler<ImportClientsCommand, ImportedClients> handler,
        CancellationToken cancellationToken)
    {
        if (ImportedRows.Refuse(RowsMember, request.Clients, ClientLimits.MaxImportedClients) is { } refusal)
        {
            return refusal.ToProblem();
        }

        var result = await handler.HandleAsync(new ImportClientsCommand(RowsOf(request)), cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(new ImportedClientsResponse(result.Value.Added, result.Value.Known))
            : result.Error!.ToProblem();
    }

    private static async Task<Results<Ok<CheckedClientImportResponse>, ProblemHttpResult>> CheckAsync(
        ImportClientsRequest request,
        IQueryHandler<CheckClientImportQuery, ClientImportCheck> handler,
        CancellationToken cancellationToken)
    {
        if (ImportedRows.Refuse(RowsMember, request.Clients, ClientLimits.MaxImportedClients) is { } refusal)
        {
            return refusal.ToProblem();
        }

        var result = await handler.HandleAsync(new CheckClientImportQuery(RowsOf(request)), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(ToResponse(result.Value)) : result.Error!.ToProblem();
    }

    private static List<NewClient> RowsOf(ImportClientsRequest request) => [.. request.Clients!.Select(ClientEndpoints.ToNewClient)];

    private static CheckedClientImportResponse ToResponse(ClientImportCheck check) =>
        new(
            [.. check.Known.Select(known => new KnownClientResponse(known.Row, known.LegalName))],
            [.. check.Problems.Select(problem => new ClientImportProblemResponse(problem.Row, JsonNamingPolicy.CamelCase.ConvertName(problem.Member), problem.Message))]);
}

using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;
using Dewiride.Erp.BuildingBlocks.Endpoints.Authorization;
using Dewiride.Erp.BuildingBlocks.Endpoints.Paging;
using Dewiride.Erp.BuildingBlocks.Endpoints.Results;
using Dewiride.Erp.BuildingBlocks.Idempotency.Http;
using Dewiride.Erp.Modules.Clients.Core.Contracts;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Application;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Application.Commands.ChangeEngagement;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Application.Commands.CreateEngagement;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Application.Commands.DeleteEngagement;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Application.Queries.GetEngagement;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Application.Queries.ListEngagements;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Endpoints.Requests;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Endpoints.Responses;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Endpoints;

// A contract with a client is part of what the company keeps of the client, so whoever reads or changes the client reads or
// changes it, its amounts included.
internal static class EngagementEndpoints
{
    public const string GetRouteName = "Clients.Core.GetEngagement";

    public static void Map(RouteGroupBuilder group)
    {
        var routes = group.MapGroup("/clients/{id:guid}/engagements");

        routes.MapGet("/", ListAsync)
            .WithName("Clients.Core.ListEngagements")
            .WithSummary("Lists the contracts with a client: running ones first, then those not started, then ended ones, the latest start first, unless the caller sorts them.")
            .RequirePermission(CorePermissions.ReadClients);

        routes.MapGet("/{engagementId:guid}", GetAsync)
            .WithName(GetRouteName)
            .WithSummary("Describes one contract with a client.")
            .RequirePermission(CorePermissions.ReadClients);

        routes.MapPost("/", CreateAsync)
            .WithName("Clients.Core.CreateEngagement")
            .WithSummary("Records a contract with a client, in the client's currency.")
            .RequirePermission(CorePermissions.ChangeClients)
            .RequireIdempotencyKey()
            .ProducesProblem(StatusCodes.Status409Conflict);

        routes.MapPut("/{engagementId:guid}", ChangeAsync)
            .WithName("Clients.Core.ChangeEngagement")
            .WithSummary("Replaces the terms of a contract with a client, its rates and milestones included.")
            .RequirePermission(CorePermissions.ChangeClients)
            .ProducesProblem(StatusCodes.Status409Conflict);

        routes.MapDelete("/{engagementId:guid}", DeleteAsync)
            .WithName("Clients.Core.DeleteEngagement")
            .WithSummary("Deletes a contract with a client that was recorded by mistake.")
            .RequirePermission(CorePermissions.ChangeClients)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static EngagementResponse ToResponse(EngagementDetails details) =>
        new(
            details.Id,
            details.Name,
            details.StartsOn,
            details.EndsOn,
            details.State,
            details.Billing,
            details.Currency,
            details.Amount,
            [.. details.Rates.Select(rate => new EngagementRateResponse(rate.DesignationId, rate.DesignationName, rate.Unit, rate.Amount, rate.EffectiveFrom))],
            [.. details.Milestones.Select(milestone => new EngagementMilestoneResponse(milestone.Id, milestone.Name, milestone.Amount, milestone.ExpectedOn))],
            details.OrderNumber,
            details.OrderDate,
            details.ResponsibleId,
            details.ResponsibleName,
            details.ResponsibleActive,
            details.ReminderDays,
            details.Version);

    private static EngagementSummaryResponse ToResponse(EngagementSummary summary) =>
        new(summary.Id, summary.Name, summary.StartsOn, summary.EndsOn, summary.State, summary.Billing, summary.Currency, summary.Amount, summary.ResponsibleName);

    private static EngagementInput InputOf(CreateEngagementRequest request) =>
        new(
            request.Name,
            request.StartsOn!.Value,
            request.EndsOn,
            request.Billing,
            request.Amount,
            RatesOf(request.Rates),
            MilestonesOf(request.Milestones),
            request.OrderNumber,
            request.OrderDate,
            request.ResponsibleId!.Value,
            request.ReminderDays);

    private static EngagementInput InputOf(ChangeEngagementRequest request) =>
        new(
            request.Name,
            request.StartsOn!.Value,
            request.EndsOn,
            request.Billing,
            request.Amount,
            RatesOf(request.Rates),
            MilestonesOf(request.Milestones),
            request.OrderNumber,
            request.OrderDate,
            request.ResponsibleId!.Value,
            request.ReminderDays);

    private static IReadOnlyList<RateInput> RatesOf(IReadOnlyList<EngagementRateRequest>? rates) =>
        [.. (rates ?? []).Select(rate => new RateInput(rate.DesignationId!.Value, rate.Unit, rate.Amount!.Value, rate.EffectiveFrom!.Value))];

    private static IReadOnlyList<MilestoneInput> MilestonesOf(IReadOnlyList<EngagementMilestoneRequest>? milestones) =>
        [.. (milestones ?? []).Select(milestone => new MilestoneInput(milestone.Id, milestone.Name, milestone.Amount!.Value, milestone.ExpectedOn!.Value))];

    private static async Task<Results<Ok<PagedResponse<EngagementSummaryResponse>>, ProblemHttpResult>> ListAsync(
        Guid id,
        [AsParameters] PagingParameters paging,
        IQueryHandler<ListEngagementsQuery, PagedResult<EngagementSummary>> handler,
        CancellationToken cancellationToken)
    {
        var request = paging.ToListRequest();
        if (request.IsFailure)
        {
            return request.Error!.ToProblem();
        }

        var result = await handler.HandleAsync(new ListEngagementsQuery(id, request.Value), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(result.Value.ToResponse(ToResponse)) : result.Error!.ToProblem();
    }

    private static Task<Results<Ok<EngagementResponse>, ProblemHttpResult>> GetAsync(
        Guid id,
        Guid engagementId,
        IQueryHandler<GetEngagementQuery, EngagementDetails> handler,
        CancellationToken cancellationToken) =>
        ReadAsync(handler, id, engagementId, cancellationToken);

    private static async Task<Results<Created<EngagementResponse>, ProblemHttpResult>> CreateAsync(
        Guid id,
        CreateEngagementRequest request,
        ICommandHandler<CreateEngagementCommand, Guid> handler,
        IQueryHandler<GetEngagementQuery, EngagementDetails> records,
        LinkGenerator links,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var created = await handler.HandleAsync(new CreateEngagementCommand(id, InputOf(request)), cancellationToken);
        if (created.IsFailure)
        {
            return created.Error!.ToProblem();
        }

        var saved = await records.HandleAsync(new GetEngagementQuery(id, created.Value), cancellationToken);
        if (saved.IsFailure)
        {
            return saved.Error!.ToProblem();
        }

        var location = links.GetPathByName(httpContext, GetRouteName, new { id, engagementId = created.Value })
            ?? throw new InvalidOperationException($"No endpoint is named '{GetRouteName}'.");

        return TypedResults.Created(location, ToResponse(saved.Value));
    }

    private static async Task<Results<Ok<EngagementResponse>, ProblemHttpResult>> ChangeAsync(
        Guid id,
        Guid engagementId,
        ChangeEngagementRequest request,
        ICommandHandler<ChangeEngagementCommand, Guid> handler,
        IQueryHandler<GetEngagementQuery, EngagementDetails> records,
        CancellationToken cancellationToken)
    {
        var changed = await handler.HandleAsync(new ChangeEngagementCommand(id, engagementId, InputOf(request), request.Version!), cancellationToken);

        return changed.IsFailure ? changed.Error!.ToProblem() : await ReadAsync(records, id, changed.Value, cancellationToken);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        Guid id,
        Guid engagementId,
        ICommandHandler<DeleteEngagementCommand, Guid> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new DeleteEngagementCommand(id, engagementId), cancellationToken);

        return result.IsSuccess ? TypedResults.NoContent() : result.Error!.ToProblem();
    }

    private static async Task<Results<Ok<EngagementResponse>, ProblemHttpResult>> ReadAsync(
        IQueryHandler<GetEngagementQuery, EngagementDetails> records,
        Guid id,
        Guid engagementId,
        CancellationToken cancellationToken)
    {
        var result = await records.HandleAsync(new GetEngagementQuery(id, engagementId), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(ToResponse(result.Value)) : result.Error!.ToProblem();
    }
}

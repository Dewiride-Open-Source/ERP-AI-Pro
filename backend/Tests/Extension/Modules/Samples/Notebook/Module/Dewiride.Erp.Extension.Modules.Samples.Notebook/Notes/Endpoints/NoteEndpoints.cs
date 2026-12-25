using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;
using Dewiride.Erp.BuildingBlocks.Endpoints.Authorization;
using Dewiride.Erp.BuildingBlocks.Endpoints.Paging;
using Dewiride.Erp.BuildingBlocks.Endpoints.Results;
using Dewiride.Erp.BuildingBlocks.Idempotency.Http;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Contracts;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Application;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Application.Commands.CreateNote;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Application.Queries.GetNote;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Application.Queries.ListNotes;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Endpoints.Requests;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Endpoints.Responses;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Endpoints;

internal static class NoteEndpoints
{
    public const string GetRouteName = "Samples.Notebook.GetNote";

    public static void Map(RouteGroupBuilder group)
    {
        var routes = group.MapGroup("/notes");

        routes.MapGet("/", ListAsync)
            .WithName("Samples.Notebook.ListNotes")
            .WithSummary("Lists the notes, by name unless the caller sorts them.")
            .RequirePermission(NotebookPermissions.ReadNotes);

        routes.MapGet("/{id:guid}", GetAsync)
            .WithName(GetRouteName)
            .WithSummary("Describes one note.")
            .RequirePermission(NotebookPermissions.ReadNotes);

        routes.MapPost("/", CreateAsync)
            .WithName("Samples.Notebook.CreateNote")
            .WithSummary("Adds one note.")
            .RequirePermission(NotebookPermissions.CreateNotes)
            .RequireIdempotencyKey();
    }

    private static NoteResponse ToResponse(NoteDetails details) =>
        new(details.Id, details.Name);

    private static async Task<Results<Ok<PagedResponse<NoteResponse>>, ProblemHttpResult>> ListAsync(
        [AsParameters] PagingParameters paging,
        IQueryHandler<ListNotesQuery, PagedResult<NoteDetails>> handler,
        CancellationToken cancellationToken)
    {
        var request = paging.ToListRequest();
        if (request.IsFailure)
        {
            return request.Error!.ToProblem();
        }

        var result = await handler.HandleAsync(new ListNotesQuery(request.Value), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(result.Value.ToResponse(ToResponse)) : result.Error!.ToProblem();
    }

    private static async Task<Results<Ok<NoteResponse>, ProblemHttpResult>> GetAsync(
        Guid id,
        IQueryHandler<GetNoteQuery, NoteDetails> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetNoteQuery(id), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(ToResponse(result.Value)) : result.Error!.ToProblem();
    }

    private static async Task<Results<Created<NoteResponse>, ProblemHttpResult>> CreateAsync(
        CreateNoteRequest request,
        ICommandHandler<CreateNoteCommand, Guid> handler,
        IQueryHandler<GetNoteQuery, NoteDetails> records,
        LinkGenerator links,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var created = await handler.HandleAsync(new CreateNoteCommand(request.Name!), cancellationToken);
        if (created.IsFailure)
        {
            return created.Error!.ToProblem();
        }

        var saved = await records.HandleAsync(new GetNoteQuery(created.Value), cancellationToken);
        if (saved.IsFailure)
        {
            return saved.Error!.ToProblem();
        }

        var location = links.GetPathByName(httpContext, GetRouteName, new { id = created.Value })
            ?? throw new InvalidOperationException($"No endpoint is named '{GetRouteName}'.");

        return TypedResults.Created(location, ToResponse(saved.Value));
    }
}

using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Endpoints.Authorization;
using Dewiride.Erp.BuildingBlocks.Endpoints.Results;
using Dewiride.Erp.BuildingBlocks.Idempotency.Http;
using Dewiride.Erp.Modules.Finance.Core.Contracts;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Application;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Application.Commands.ChangeGstRegistration;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Application.Commands.ChangeLetterOfUndertaking;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Application.Commands.DeleteLetterOfUndertaking;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Application.Commands.EnterGstRegistration;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Application.Commands.EnterLetterOfUndertaking;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Application.Queries.GetGstRegistration;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Endpoints.Requests;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Endpoints.Responses;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Endpoints;

// A letter is read with the registration and has no address to read it at alone, so entering one answers the address it is changed
// at. A change names the version it was made from and takes no idempotency key: repeated, it finds the record at a newer version
// and is refused. Every save answers the registration read again, so its versions are the ones to change next.
internal static class GstRegistrationEndpoints
{
    public const string GetRouteName = "Finance.Core.GetGstRegistration";

    public const string ChangeLetterRouteName = "Finance.Core.ChangeLetterOfUndertaking";

    public static void Map(RouteGroupBuilder group)
    {
        var routes = group.MapGroup("/gst-registration");

        routes.MapGet("/", GetAsync)
            .WithName(GetRouteName)
            .WithSummary("Describes the company's own GST registration with its letters of undertaking.")
            .RequirePermission(CorePermissions.ReadGstRegistration);

        routes.MapPost("/", EnterAsync)
            .WithName("Finance.Core.EnterGstRegistration")
            .WithSummary("Enters the company's GSTIN.")
            .RequirePermission(CorePermissions.ChangeGstRegistration)
            .RequireIdempotencyKey()
            .ProducesProblem(StatusCodes.Status409Conflict);

        routes.MapPut("/", ChangeAsync)
            .WithName("Finance.Core.ChangeGstRegistration")
            .WithSummary("Changes the company's GSTIN; its letters of undertaking stay.")
            .RequirePermission(CorePermissions.ChangeGstRegistration)
            .ProducesProblem(StatusCodes.Status409Conflict);

        routes.MapPost("/letters-of-undertaking", EnterLetterAsync)
            .WithName("Finance.Core.EnterLetterOfUndertaking")
            .WithSummary("Enters the letter of undertaking of a financial year.")
            .RequirePermission(CorePermissions.ChangeGstRegistration)
            .RequireIdempotencyKey()
            .ProducesProblem(StatusCodes.Status409Conflict);

        routes.MapPut("/letters-of-undertaking/{financialYear}", ChangeLetterAsync)
            .WithName(ChangeLetterRouteName)
            .WithSummary("Changes the number of the letter of undertaking of a financial year.")
            .RequirePermission(CorePermissions.ChangeGstRegistration)
            .ProducesProblem(StatusCodes.Status409Conflict);

        routes.MapDelete("/letters-of-undertaking/{financialYear}", DeleteLetterAsync)
            .WithName("Finance.Core.DeleteLetterOfUndertaking")
            .WithSummary("Deletes the letter of undertaking of a financial year.")
            .RequirePermission(CorePermissions.ChangeGstRegistration)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static GstRegistrationResponse ToResponse(GstRegistrationDetails details) =>
        new(
            details.Gstin,
            details.StateCode,
            details.StateName,
            details.CurrentFinancialYear.Label,
            [.. details.LettersOfUndertaking.Select(letter => new LetterOfUndertakingResponse(letter.FinancialYear.Label, letter.Number, letter.Version))],
            details.Version);

    private static async Task<Results<Ok<GstRegistrationResponse>, ProblemHttpResult>> GetAsync(
        IQueryHandler<GetGstRegistrationQuery, GstRegistrationDetails> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetGstRegistrationQuery(), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(ToResponse(result.Value)) : result.Error!.ToProblem();
    }

    private static async Task<Results<Created<GstRegistrationResponse>, ProblemHttpResult>> EnterAsync(
        EnterGstRegistrationRequest request,
        ICommandHandler<EnterGstRegistrationCommand, Guid> handler,
        IQueryHandler<GetGstRegistrationQuery, GstRegistrationDetails> records,
        LinkGenerator links,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var entered = await handler.HandleAsync(new EnterGstRegistrationCommand(request.Gstin), cancellationToken);

        return entered.IsFailure
            ? entered.Error!.ToProblem()
            : await CreatedAsync(records, PathOf(links, httpContext, GetRouteName, values: null), cancellationToken);
    }

    private static async Task<Results<Ok<GstRegistrationResponse>, ProblemHttpResult>> ChangeAsync(
        ChangeGstRegistrationRequest request,
        ICommandHandler<ChangeGstRegistrationCommand, Guid> handler,
        IQueryHandler<GetGstRegistrationQuery, GstRegistrationDetails> records,
        CancellationToken cancellationToken)
    {
        var changed = await handler.HandleAsync(new ChangeGstRegistrationCommand(request.Gstin, request.Version!), cancellationToken);

        return changed.IsFailure ? changed.Error!.ToProblem() : await GetAsync(records, cancellationToken);
    }

    private static async Task<Results<Created<GstRegistrationResponse>, ProblemHttpResult>> EnterLetterAsync(
        EnterLetterOfUndertakingRequest request,
        ICommandHandler<EnterLetterOfUndertakingCommand, Guid> handler,
        IQueryHandler<GetGstRegistrationQuery, GstRegistrationDetails> records,
        LinkGenerator links,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var entered = await handler.HandleAsync(new EnterLetterOfUndertakingCommand(request.FinancialYear!, request.Number), cancellationToken);

        return entered.IsFailure
            ? entered.Error!.ToProblem()
            : await CreatedAsync(records, PathOf(links, httpContext, ChangeLetterRouteName, new { financialYear = request.FinancialYear }), cancellationToken);
    }

    private static async Task<Results<Ok<GstRegistrationResponse>, ProblemHttpResult>> ChangeLetterAsync(
        string financialYear,
        ChangeLetterOfUndertakingRequest request,
        ICommandHandler<ChangeLetterOfUndertakingCommand, Guid> handler,
        IQueryHandler<GetGstRegistrationQuery, GstRegistrationDetails> records,
        CancellationToken cancellationToken)
    {
        var changed = await handler.HandleAsync(new ChangeLetterOfUndertakingCommand(financialYear, request.Number, request.Version!), cancellationToken);

        return changed.IsFailure ? changed.Error!.ToProblem() : await GetAsync(records, cancellationToken);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteLetterAsync(
        string financialYear,
        ICommandHandler<DeleteLetterOfUndertakingCommand, Guid> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new DeleteLetterOfUndertakingCommand(financialYear), cancellationToken);

        return result.IsSuccess ? TypedResults.NoContent() : result.Error!.ToProblem();
    }

    private static async Task<Results<Created<GstRegistrationResponse>, ProblemHttpResult>> CreatedAsync(
        IQueryHandler<GetGstRegistrationQuery, GstRegistrationDetails> records,
        string location,
        CancellationToken cancellationToken)
    {
        var registration = await records.HandleAsync(new GetGstRegistrationQuery(), cancellationToken);

        return registration.IsSuccess ? TypedResults.Created(location, ToResponse(registration.Value)) : registration.Error!.ToProblem();
    }

    private static string PathOf(LinkGenerator links, HttpContext httpContext, string routeName, object? values) =>
        links.GetPathByName(httpContext, routeName, values) ?? throw new InvalidOperationException($"No endpoint is named '{routeName}'.");
}

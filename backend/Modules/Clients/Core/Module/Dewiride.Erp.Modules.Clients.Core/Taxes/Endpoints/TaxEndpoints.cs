using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Endpoints.Authorization;
using Dewiride.Erp.BuildingBlocks.Endpoints.Results;
using Dewiride.Erp.Modules.Clients.Core.Contracts;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;
using Dewiride.Erp.Modules.Clients.Core.Taxes.Application;
using Dewiride.Erp.Modules.Clients.Core.Taxes.Application.Queries.GetClientTaxes;
using Dewiride.Erp.Modules.Clients.Core.Taxes.Application.Queries.ListTaxDeductions;
using Dewiride.Erp.Modules.Clients.Core.Taxes.Endpoints.Requests;
using Dewiride.Erp.Modules.Clients.Core.Taxes.Endpoints.Responses;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace Dewiride.Erp.Modules.Clients.Core.Taxes.Endpoints;

internal static class TaxEndpoints
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapGet("/clients/{id:guid}/taxes", GetAsync)
            .WithName("Clients.Core.GetClientTaxes")
            .WithSummary("Tells which GST an invoice for services to a client carries on a date and what the client deducts from a payment.")
            .RequirePermission(CorePermissions.ReadClients);

        group.MapGet("/tax-deductions", ListAsync)
            .WithName("Clients.Core.ListTaxDeductions")
            .WithSummary("Lists what a client can deduct tax for, with the rate, the provision and the limits of a date.")
            .RequirePermission(CorePermissions.ReadClients);
    }

    private static ClientTaxesResponse ToResponse(ClientTaxesDetails details) =>
        new(
            details.On,
            details.Taxes.Gst is { } gst
                ? new ClientGstResponse(gst.Treatment, gst.CompanyStateCode, details.CompanyStateName, gst.FinancialYear.Label, gst.LetterOfUndertaking, gst.LetterOfUndertakingMissing)
                : null,
            details.Taxes.Deduction is { } deduction ? ToResponse(deduction) : null);

    private static TaxDeductionResponse ToResponse(TaxDeductionTerms terms) =>
        new(terms.Deduction, terms.Rate?.Value, terms.Provision, [.. terms.Limits.Select(limit => new TaxDeductionLimitResponse(limit.Measure, limit.Amount.Amount))]);

    private static async Task<Results<Ok<ClientTaxesResponse>, ProblemHttpResult>> GetAsync(
        Guid id,
        [AsParameters] GetClientTaxesRequest request,
        IQueryHandler<GetClientTaxesQuery, ClientTaxesDetails> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetClientTaxesQuery(id, request.On), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(ToResponse(result.Value)) : result.Error!.ToProblem();
    }

    private static async Task<Results<Ok<TaxDeductionsResponse>, ProblemHttpResult>> ListAsync(
        [AsParameters] ListTaxDeductionsRequest request,
        IQueryHandler<ListTaxDeductionsQuery, TaxDeductionList> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ListTaxDeductionsQuery(request.On), cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(new TaxDeductionsResponse(result.Value.On, [.. result.Value.Deductions.Select(ToResponse)]))
            : result.Error!.ToProblem();
    }
}

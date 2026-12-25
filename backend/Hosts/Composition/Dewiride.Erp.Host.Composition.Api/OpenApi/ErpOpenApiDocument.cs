using Dewiride.Erp.BuildingBlocks.Authentication.OpenApi;
using Dewiride.Erp.BuildingBlocks.Endpoints.OpenApi;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Hosting;
using Scalar.AspNetCore;

namespace Dewiride.Erp.Host.Composition.Api.OpenApi;

// An API program registers the document itself, with this literal call:
//
//     builder.Services.AddOpenApi("erp", ErpOpenApiDocument.Configure);
//
// The XML documentation generator of Microsoft.AspNetCore.OpenApi intercepts only a call whose document name is a literal, and
// writes the descriptions of the projects referenced by the assembly that holds the call, so a call made here would leave out
// the modules that only the program references.
public static class ErpOpenApiDocument
{
    public const string RoutePattern = "/openapi/{documentName}.json";

    public static void Configure(OpenApiOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        ErpOpenApiOptions.Configure(options);
        options.AddErpSecurityDescription();
    }

    internal static void MapErpOpenApi(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            return;
        }

        app.MapOpenApi(RoutePattern).AllowAnonymous();
        app.MapScalarApiReference(options => options
            .WithTitle(ErpOpenApiOptions.Title)
            .WithOpenApiRoutePattern(RoutePattern)
            .AddDocument(ErpOpenApiOptions.DocumentName))
            .AllowAnonymous();
    }
}

using Dewiride.Erp.Testing.Finance;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Dewiride.Erp.Testing.EndToEnd.Finance;

// A spec that shows the company before its GST number is entered starts from there through the resets route, because no person can
// take the number away again. Like the other test routes, it is the test host's own: anonymous, taking no antiforgery token
// whether or not the request carries a session, and mapped only in the Testing environment.
public static class CompanyGstRoutes
{
    public const string ResetsPath = "/api/__test/company-gst/resets";

    public static void Map(IEndpointRouteBuilder routes)
    {
        ArgumentNullException.ThrowIfNull(routes);

        var environment = routes.ServiceProvider.GetRequiredService<IHostEnvironment>();
        if (!environment.IsEnvironment(EndToEndHost.EnvironmentName))
        {
            throw new InvalidOperationException(
                $"Anyone can remove the company's GST registration here, so the route is mapped only in the {EndToEndHost.EnvironmentName} environment; this host runs in {environment.EnvironmentName}.");
        }

        routes.MapPost(ResetsPath, ResetAsync).AllowAnonymous().DisableAntiforgery();
    }

    private static async Task<NoContent> ResetAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        await CompanyGstResets.ResetAsync(services, cancellationToken);

        return TypedResults.NoContent();
    }
}

using Dewiride.Erp.BuildingBlocks.Application.Actors;
using Dewiride.Erp.BuildingBlocks.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Dewiride.Erp.Testing.EndToEnd.OwnRecord;

// The shell shows a page before the person's own record, which holds the theme they saved, has reached it, so a spec that drives
// a page in that moment holds the record back: from a PUT to a DELETE here, GET /api/identity/users/me answers the person signed
// in to the call only once the hold has gone, and everybody else at once. A call nobody is signed in to is refused, as the API
// refuses every anonymous call that needs a person. Like the other test routes, it is the test host's own: anonymous, taking no
// antiforgery token whether or not the request carries a session, and mapped only in the Testing environment.
public static class OwnRecordHold
{
    public const string Path = "/api/__test/own-record/hold";

    public static void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<HeldOwnRecords>();
        services.AddSingleton<IStartupFilter>(provider => provider.GetRequiredService<HeldOwnRecords>());
    }

    public static void Map(IEndpointRouteBuilder routes)
    {
        ArgumentNullException.ThrowIfNull(routes);

        var environment = routes.ServiceProvider.GetRequiredService<IHostEnvironment>();
        if (!environment.IsEnvironment(EndToEndHost.EnvironmentName))
        {
            throw new InvalidOperationException(
                $"Anyone signed in can keep their own record from being answered here, so the route is mapped only in the {EndToEndHost.EnvironmentName} environment; this host runs in {environment.EnvironmentName}.");
        }

        routes.MapPut(Path, (IActorContext actor, HeldOwnRecords records) => Answer(actor, records.Hold)).AllowAnonymous().DisableAntiforgery();
        routes.MapDelete(Path, (IActorContext actor, HeldOwnRecords records) => Answer(actor, records.LetGo)).AllowAnonymous().DisableAntiforgery();
    }

    private static Results<NoContent, ProblemHttpResult> Answer(IActorContext actor, Action<Guid> change)
    {
        if (!actor.IsAuthenticated)
        {
            return TypedResults.Problem(title: AuthenticationProblems.UnauthenticatedTitle, statusCode: StatusCodes.Status401Unauthorized);
        }

        change(actor.ActorId);

        return TypedResults.NoContent();
    }
}

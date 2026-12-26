using System.Collections.Concurrent;
using Dewiride.Erp.BuildingBlocks.Application.Actors;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Dewiride.Erp.Testing.EndToEnd.OwnRecord;

internal sealed class HeldOwnRecords : IStartupFilter
{
    private const string OwnRecordRoute = "/api/identity/users/me";

    private readonly ConcurrentDictionary<Guid, TaskCompletionSource> _holds = new();

    public void Hold(Guid person) => _holds.TryAdd(person, new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));

    public void LetGo(Guid person)
    {
        if (_holds.TryRemove(person, out var hold))
        {
            hold.SetResult();
        }
    }

    // The answer waits as it starts, when the request has been signed in and nothing of the database is in use any more.
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use((context, following) =>
        {
            if (context.Request.Path == OwnRecordRoute)
            {
                context.Response.OnStarting(() => WhenLetGoAsync(context));
            }

            return following(context);
        });
        next(app);
    };

    private Task WhenLetGoAsync(HttpContext context)
    {
        var actor = context.RequestServices.GetRequiredService<IActorContext>();

        return _holds.TryGetValue(actor.ActorId, out var hold) ? hold.Task.WaitAsync(context.RequestAborted) : Task.CompletedTask;
    }
}

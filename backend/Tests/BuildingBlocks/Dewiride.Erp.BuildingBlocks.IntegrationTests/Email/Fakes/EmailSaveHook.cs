using Dewiride.Erp.BuildingBlocks.Email.Persistence;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Email.Fakes;

// Runs an action of the test once, as the next save of its host's email context begins, so a test queues the same email from
// elsewhere at that point.
internal sealed class EmailSaveHook : SaveChangesInterceptor
{
    private Func<Task>? _beforeNextSave;

    public static void Register(IServiceCollection services) =>
        services
            .AddSingleton<EmailSaveHook>()
            .ConfigureDbContext<EmailDbContext>((provider, options) => options.AddInterceptors(provider.GetRequiredService<EmailSaveHook>()));

    public void BeforeNextSave(Func<Task> action) => Volatile.Write(ref _beforeNextSave, action);

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (Interlocked.Exchange(ref _beforeNextSave, null) is { } action)
        {
            await action();
        }

        return result;
    }
}

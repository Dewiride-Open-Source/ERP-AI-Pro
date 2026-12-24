using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Persistence;
using Dewiride.Erp.BuildingBlocks.Email.Sending;
using Dewiride.Erp.Testing.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Dewiride.Erp.Testing.Email;

// Hands one queued email of a host whose job loop does not run to the job that sends it, and runs one attempt.
public sealed class EmailDriver(IServiceProvider services)
{
    public async Task<JobRunOutcome> SendAsync(EmailMessageId id, CancellationToken cancellationToken)
    {
        await services.GetRequiredService<EmailRelay>().HandOverAsync(id, cancellationToken);

        await using var scope = services.CreateAsyncScope();
        var runId = await scope.ServiceProvider.GetRequiredService<EmailDbContext>().Messages
            .Where(m => m.Id == id)
            .Select(m => m.RunId)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new InvalidOperationException($"No email has the id {id.Value}.");

        return await new JobRunnerDriver(services).RunAsync(runId, cancellationToken);
    }
}

using Dewiride.Erp.BuildingBlocks.Jobs.Domain;
using Dewiride.Erp.BuildingBlocks.Jobs.Persistence;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.BuildingBlocks.Jobs.Queue;

internal sealed class JobRunStates(JobsDbContext context) : IJobRunStates
{
    public async Task<IReadOnlyDictionary<JobRunId, JobRunState>> OfAsync(IReadOnlyCollection<JobRunId> ids, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ids);

        if (ids.Count == 0)
        {
            return new Dictionary<JobRunId, JobRunState>();
        }

        var runs = await context.Runs
            .AsNoTracking()
            .Where(r => ids.Contains(r.Id))
            .Select(r => new { r.Id, r.Status, r.DueAt, r.LastErrorCode, r.LastErrorMessage })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return runs.ToDictionary(
            run => run.Id,
            run => new JobRunState(run.Status, run.DueAt, run.LastErrorCode is { } code ? Error.Failure(code, run.LastErrorMessage ?? string.Empty) : null));
    }
}

using Dewiride.Erp.BuildingBlocks.Jobs.Domain;

namespace Dewiride.Erp.BuildingBlocks.Jobs.Queue;

// Where the runs a building block enqueued stand, for a record of its own that keeps the id of its run. A run that has been
// deleted after its retention is left out of the answer.
public interface IJobRunStates
{
    Task<IReadOnlyDictionary<JobRunId, JobRunState>> OfAsync(IReadOnlyCollection<JobRunId> ids, CancellationToken cancellationToken);
}

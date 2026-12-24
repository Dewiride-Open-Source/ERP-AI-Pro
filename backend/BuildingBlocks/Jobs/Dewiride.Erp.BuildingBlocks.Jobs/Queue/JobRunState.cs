using Dewiride.Erp.BuildingBlocks.Jobs.Domain;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.BuildingBlocks.Jobs.Queue;

// The error is that of the latest failed attempt, null when none has failed since the run was enqueued, last re-run or last
// succeeded.
public sealed record JobRunState(JobRunStatus Status, DateTimeOffset DueAt, Error? LastError);

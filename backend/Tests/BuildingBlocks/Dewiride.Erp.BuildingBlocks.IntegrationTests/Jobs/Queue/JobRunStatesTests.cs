using Dewiride.Erp.BuildingBlocks.IntegrationTests.Jobs.Fakes;
using Dewiride.Erp.BuildingBlocks.Jobs.Definitions;
using Dewiride.Erp.BuildingBlocks.Jobs.Domain;
using Dewiride.Erp.BuildingBlocks.Jobs.Queue;
using Dewiride.Erp.Testing.Jobs;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Jobs.Queue;

public sealed class JobRunStatesTests
{
    [Fact]
    public async Task OfAsync_RunsInSeveralStates_AnswersEachWithWhenItIsDueAndWhatWentWrong()
    {
        var name = JobsDatabase.NewName("states");
        await using var jobs = JobsDatabase.Create(services => services.AddSingleton(JobScript.Succeeding()).AddJob<ScriptedJob>(JobsDatabase.Definition(name)));
        var pending = await SeedAsync(jobs, name, JobRunStatus.Pending);
        var failed = await SeedAsync(jobs, name, JobRunStatus.Failed);
        var given = await SeedAsync(jobs, name, JobRunStatus.DeadLettered);
        var unknown = JobRunId.Create();

        var states = await StatesAsync(jobs, [pending, failed, given, unknown]);

        Assert.Equal(3, states.Count);
        Assert.Equal((JobRunStatus.Pending, null), (states[pending].Status, states[pending].LastError));
        Assert.Equal((JobRunStatus.Failed, JobRunSeed.DefaultErrorCode, JobRunSeed.DefaultErrorMessage), (states[failed].Status, states[failed].LastError!.Code, states[failed].LastError!.Message));
        Assert.Equal((await jobs.RunAsync(failed)).DueAt, states[failed].DueAt);
        Assert.Equal((JobRunStatus.DeadLettered, JobRunSeed.DefaultErrorCode), (states[given].Status, states[given].LastError!.Code));
    }

    [Fact]
    public async Task OfAsync_NoRuns_AnswersNone()
    {
        await using var jobs = JobsDatabase.Create(_ => { });

        Assert.Empty(await StatesAsync(jobs, []));
    }

    private static Task<JobRunId> SeedAsync(JobsDatabase jobs, string name, JobRunStatus status) =>
        JobRunSeeder.SeedAsync(jobs.First.Services, new JobRunSeed(name, JobsDatabase.NewKey(), status), TestContext.Current.CancellationToken);

    private static async Task<IReadOnlyDictionary<JobRunId, JobRunState>> StatesAsync(JobsDatabase jobs, IReadOnlyCollection<JobRunId> ids)
    {
        await using var scope = jobs.First.Services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<IJobRunStates>().OfAsync(ids, TestContext.Current.CancellationToken);
    }
}

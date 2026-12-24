namespace Dewiride.Erp.Host.Api.IntegrationTests.Jobs;

// A host whose job loop runs claims every due run of a job it defines, which in the shared test database are the runs other tests
// drive by their ids, the ones that send emails among them, so the tests of the loop run alone, after the collections that run in
// parallel.
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class JobLoopHosts
{
    public const string Name = "Job loops";
}

namespace Dewiride.Erp.Modules.Identity.Users.IntegrationTests.Persistence;

// A test that holds one of the module's locks makes every write of the test database that needs it wait for it and then fail, so
// its tests run alone, after the collections that run in parallel.
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class LockHolders
{
    public const string Name = "Lock holders";
}

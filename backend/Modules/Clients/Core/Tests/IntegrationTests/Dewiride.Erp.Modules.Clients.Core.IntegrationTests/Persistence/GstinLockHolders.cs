namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Persistence;

// A test that holds the GSTIN lock makes every other save of a client with a GSTIN in the test database wait for it and then
// fail, so its tests run alone, after the collections that run in parallel.
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class GstinLockHolders
{
    public const string Name = "GSTIN lock holders";
}

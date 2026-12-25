using Dewiride.Erp.ArchitectureRules;
using Dewiride.Erp.Testing;
using HostModules = Dewiride.Erp.Host.Composition.Modules;

namespace Dewiride.Erp.ArchitectureTests;

public sealed class CommunityScope : ArchitectureScope, IAsyncDisposable
{
    private readonly ErpApiFactory _factory;

    public CommunityScope()
        : this(new ErpApiFactory())
    {
    }

    private CommunityScope(ErpApiFactory factory)
        : base(CommunityRoot, RepositoryPaths.Combine("backend"), HostModules.All, () => factory.Services)
    {
        _factory = factory;
    }

    public ValueTask DisposeAsync() => _factory.DisposeAsync();
}

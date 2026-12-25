using Dewiride.Erp.ArchitectureRules;
using Dewiride.Erp.Extension.Host.Api;
using Dewiride.Erp.Extension.Testing;
using Dewiride.Erp.Testing;

namespace Dewiride.Erp.Extension.ArchitectureTests;

public sealed class ExtensionScope : ArchitectureScope, IAsyncDisposable
{
    public const string Root = "Dewiride.Erp.Extension";

    private readonly ExtensionApiFactory _factory;

    public ExtensionScope()
        : this(new ExtensionApiFactory())
    {
    }

    private ExtensionScope(ExtensionApiFactory factory)
        : base(Root, RepositoryPaths.Combine("backend", "Tests", "Extension"), ExtensionApi.Modules, () => factory.Services)
    {
        _factory = factory;
    }

    public ValueTask DisposeAsync() => _factory.DisposeAsync();
}

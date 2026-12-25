using Dewiride.Erp.Extension.Host.Api;
using Dewiride.Erp.Testing;
using Microsoft.Extensions.Hosting;

namespace Dewiride.Erp.Extension.Testing;

public sealed class ExtensionApiFactory : ApiFactory<ExtensionApi, ExtensionApiFactory>
{
    public ExtensionApiFactory()
        : this(Environments.Development)
    {
    }

    private ExtensionApiFactory(string environment)
        : base(environment)
    {
    }

    public static ExtensionApiFactory ForEnvironment(string environment) => new(environment);
}

using Dewiride.Erp.BuildingBlocks.Modules;
using Dewiride.Erp.Extension.Modules.Samples.Notebook;
using CommunityModules = Dewiride.Erp.Host.Composition.Modules;

namespace Dewiride.Erp.Extension.Host.Api;

// The module list of this program: every Community module and its own. The type also names the program's assembly for the test
// factory, which finds the entry point through it.
public sealed class ExtensionApi
{
    private ExtensionApi()
    {
    }

    public static IReadOnlyList<IModule> Modules { get; } = [.. CommunityModules.All, new NotebookModule()];
}

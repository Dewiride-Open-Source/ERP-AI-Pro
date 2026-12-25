using System.Reflection;
using ArchUnitNET.Loader;
using Dewiride.Erp.BuildingBlocks.Modules;
using Architecture = ArchUnitNET.Domain.Architecture;

namespace Dewiride.Erp.ArchitectureRules;

// What the rules run over: one source tree under a root namespace of its own, the assemblies it builds and a host that composes its
// modules. A tree beside the Community's brings its modules after the Community's in its host's list, and its rules look at its own
// code alone, while what a host composes, such as routes, jobs and tables, they look at whole.
public class ArchitectureScope
{
    public const string CommunityRoot = "Dewiride.Erp";

    public const string ContractsSuffix = ".Contracts";

    private const string BuildingBlocksLayer = ".BuildingBlocks.";

    private const string ModulesLayer = ".Modules.";

    private const string HostsLayer = ".Host.";

    private readonly Lazy<Architecture> _architecture;

    private readonly Lazy<IServiceProvider> _services;

    public ArchitectureScope(string rootNamespace, string sourceFolder, IReadOnlyList<IModule> allModules, Func<IServiceProvider> services, IReadOnlyList<Assembly>? assemblies = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootNamespace);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceFolder);
        ArgumentNullException.ThrowIfNull(allModules);
        ArgumentNullException.ThrowIfNull(services);

        RootNamespace = rootNamespace;
        Source = new SourceTree(sourceFolder);
        AllModules = allModules;
        Modules = rootNamespace == CommunityRoot ? allModules : [.. allModules.Where(module => !NameOf(module.GetType().Assembly).StartsWith(CommunityRoot + ModulesLayer, StringComparison.Ordinal))];
        Assemblies = assemblies ?? BuiltAssemblies(rootNamespace);
        ModuleAssemblies = [.. Assemblies.Where(assembly => NameOf(assembly).StartsWith(ModulesPrefix, StringComparison.Ordinal))];
        ModuleImplementations = [.. ModuleAssemblies.Where(assembly => !NameOf(assembly).EndsWith(ContractsSuffix, StringComparison.Ordinal))];
        BuildingBlocks = [.. Assemblies.Where(assembly => NameOf(assembly).StartsWith(BuildingBlocksPrefix, StringComparison.Ordinal))];
        _architecture = new Lazy<Architecture>(() => new ArchLoader().LoadAssemblies([.. Assemblies]).Build());
        _services = new Lazy<IServiceProvider>(services);
    }

    public string RootNamespace { get; }

    public string BuildingBlocksPrefix => RootNamespace + BuildingBlocksLayer;

    public string ModulesPrefix => RootNamespace + ModulesLayer;

    public SourceTree Source { get; }

    // The host's whole list, the Community's modules included.
    public IReadOnlyList<IModule> AllModules { get; }

    // The tree's own modules of the host's list.
    public IReadOnlyList<IModule> Modules { get; }

    public IReadOnlyList<Assembly> Assemblies { get; }

    public IReadOnlyList<Assembly> ModuleAssemblies { get; }

    public IReadOnlyList<Assembly> ModuleImplementations { get; }

    public IReadOnlyList<Assembly> BuildingBlocks { get; }

    public Architecture Architecture => _architecture.Value;

    public IServiceProvider Services => _services.Value;

    public IModule? ModuleOf(Assembly assembly) => AllModules.SingleOrDefault(module => module.GetType().Assembly == assembly);

    internal static string NameOf(Assembly assembly) => assembly.GetName().Name!;

    internal bool IsModule(string assembly) => IsInLayer(assembly, ModulesLayer);

    internal bool IsHost(string assembly) => IsInLayer(assembly, HostsLayer);

    // The name of a building block after its layer, such as Email, or null for any other assembly.
    internal string? BuildingBlockName(string assembly) =>
        IsInLayer(assembly, BuildingBlocksLayer) ? assembly[(assembly.IndexOf(BuildingBlocksLayer, StringComparison.Ordinal) + BuildingBlocksLayer.Length)..] : null;

    internal bool IsProduct(string assembly) => assembly.StartsWith($"{CommunityRoot}.", StringComparison.Ordinal) || assembly.StartsWith($"{RootNamespace}.", StringComparison.Ordinal);

    // A program whose assembly bears another root's name, as the migrator of an image does, is not among them; a tree's scope adds it.
    protected static IReadOnlyList<Assembly> BuiltAssemblies(string rootNamespace) =>
        [.. Directory.EnumerateFiles(AppContext.BaseDirectory, $"{rootNamespace}.*.dll")
            .Where(file => IsLayered(Path.GetFileNameWithoutExtension(file), rootNamespace))
            .Select(file => Assembly.Load(AssemblyName.GetAssemblyName(file)))
            .OrderBy(NameOf, StringComparer.Ordinal)];

    private static bool IsLayered(string assembly, string rootNamespace) =>
        !assembly.EndsWith("Tests", StringComparison.Ordinal) && new[] { BuildingBlocksLayer, ModulesLayer, HostsLayer }.Any(layer => assembly.StartsWith(rootNamespace + layer, StringComparison.Ordinal));

    private bool IsInLayer(string assembly, string layer) => assembly.StartsWith(CommunityRoot + layer, StringComparison.Ordinal) || assembly.StartsWith(RootNamespace + layer, StringComparison.Ordinal);
}

using Dewiride.Erp.ArchitectureRules;
using Dewiride.Erp.ArchitectureRules.Rules;
using Dewiride.Erp.BuildingBlocks.Modules;
using Dewiride.Erp.Extension.ArchitectureTests.Planted.Modules.Samples.Ledgers.Application;
using Dewiride.Erp.Extension.ArchitectureTests.Planted.Modules.Samples.Ledgers.Domain;
using Dewiride.Erp.Extension.ArchitectureTests.Planted.Modules.Samples.Ledgers.Endpoints;
using Dewiride.Erp.Extension.ArchitectureTests.Planted.Modules.Samples.Ledgers.Persistence;
using Dewiride.Erp.Extension.Host.Api;
using Xunit.Sdk;
using CommunityModules = Dewiride.Erp.Host.Composition.Modules;

namespace Dewiride.Erp.Extension.ArchitectureTests;

// Each rule reports a breach of the scope it is given: one in the types planted under a root namespace of their own, one in the files
// written for the test, one in a module list that does not match what the tree builds.
public sealed class PlantedBreachTests : IDisposable
{
    private const string PlantedRoot = "Dewiride.Erp.Extension.ArchitectureTests.Planted";

    private const string PlantedModule = "Dewiride.Erp.Extension.Modules.Samples.Ledgers";

    private const string ModuleFolder = "Modules/Samples/Ledgers";

    private const string FeatureFolder = $"{ModuleFolder}/Module/{PlantedModule}/Ledgers";

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("erp-planted-");

    [Fact]
    public void LayerRules_ADomainTypeThatUsesEntityFramework_ReportIt()
    {
        var reported = Reported(() => new LayerRules(PlantedTypes()).Domain_DependsOnlyOnKernelSharedKernelAndSystem());

        Assert.Contains(typeof(PlantedLedger).FullName!, reported, StringComparison.Ordinal);
    }

    [Fact]
    public void LayerRules_AnApplicationTypeThatUsesAspNetCore_ReportIt()
    {
        var reported = Reported(() => new LayerRules(PlantedTypes()).Application_DoesNotDependOnAspNetCore());

        Assert.Contains(typeof(PlantedHandler).FullName!, reported, StringComparison.Ordinal);
    }

    [Fact]
    public void LayerRules_AnEndpointThatUsesEntityFramework_ReportIt()
    {
        var reported = Reported(() => new LayerRules(PlantedTypes()).Endpoints_DoNotDependOnEntityFrameworkOrPersistence());

        Assert.Contains(typeof(PlantedEndpoints).FullName!, reported, StringComparison.Ordinal);
    }

    [Fact]
    public void LayerRules_AModuleThatSendsSqlOfItsOwn_ReportIt()
    {
        var reported = Reported(() => new LayerRules(PlantedTypes()).Modules_NeverSendSqlOfTheirOwn());

        Assert.Contains($"{typeof(PlantedCleanup).FullName} calls ", reported, StringComparison.Ordinal);
    }

    [Fact]
    public void ModuleCatalogRules_AHostWithoutTheTreesModule_ReportIt()
    {
        var reported = Reported(() => new ModuleCatalogRules(Scope(ExtensionScope.Root, CommunityModules.All)).HostCatalog_ListsEveryReferencedModuleExactlyOnce());

        Assert.Equal("Dewiride.Erp.Extension.Modules.Samples.Notebook is built and missing from the host's module list", reported);
    }

    [Fact]
    public void ModuleCatalogRules_AModuleOfAnotherRoot_ReportIt()
    {
        var reported = Reported(() => new ModuleCatalogRules(Scope(PlantedRoot, ExtensionApi.Modules)).HostCatalog_ListsEveryReferencedModuleExactlyOnce());

        Assert.Equal($"Dewiride.Erp.Extension.Modules.Samples.Notebook is in the host's module list and is no module assembly under {PlantedRoot}.Modules.", reported);
    }

    [Fact]
    public void SourceLayoutRules_AFileThatDeclaresAnotherNamespace_ReportIt()
    {
        WriteModule();
        Write($"{FeatureFolder}/Domain/Ledger.cs", $"namespace {PlantedModule};");

        var reported = Reported(() => new SourceLayoutRules(Scope(ExtensionScope.Root, [])).EveryFile_DeclaresTheNamespaceOfItsFolder());

        Assert.Equal($"{FeatureFolder}/Domain/Ledger.cs declares '{PlantedModule}' instead of '{PlantedModule}.Ledgers.Domain'", reported);
    }

    [Fact]
    public void SourceLayoutRules_AModuleWithoutItsOtherProjects_ReportEachOfThem()
    {
        WriteModule();

        var reported = Reported(() => new SourceLayoutRules(Scope(ExtensionScope.Root, [])).EveryModule_HasTheFourProjectsAndAReadme());

        Assert.Equal(
            [
                $"{ModuleFolder} has no README.md",
                $"{ModuleFolder} lacks Contracts/{PlantedModule}.Contracts/{PlantedModule}.Contracts.csproj",
                $"{ModuleFolder} lacks Tests/UnitTests/{PlantedModule}.UnitTests/{PlantedModule}.UnitTests.csproj",
                $"{ModuleFolder} lacks Tests/IntegrationTests/{PlantedModule}.IntegrationTests/{PlantedModule}.IntegrationTests.csproj",
            ],
            reported.Split(Environment.NewLine));
    }

    [Fact]
    public void SourceLayoutRules_ATreeWithoutAModule_ReportNothing()
    {
        Write("Hosts/Api/Program.cs", "return;");

        var report = Record.Exception(() =>
        {
            var rules = new SourceLayoutRules(Scope(ExtensionScope.Root, []));
            rules.EveryFile_DeclaresTheNamespaceOfItsFolder();
            rules.EveryModule_HasTheFourProjectsAndAReadme();
            rules.EveryFolder_HoldsAtMostTwelveSourceFiles();
        });

        Assert.Null(report);
    }

    [Fact]
    public void SourceLayoutRules_AFolderOfThirteenFiles_ReportIt()
    {
        WriteModule();
        foreach (var number in Enumerable.Range(1, 13))
        {
            Write($"{FeatureFolder}/Domain/Ledger{number}.cs", $"namespace {PlantedModule}.Ledgers.Domain;");
        }

        var reported = Reported(() => new SourceLayoutRules(Scope(ExtensionScope.Root, [])).EveryFolder_HoldsAtMostTwelveSourceFiles());

        Assert.Equal($"{FeatureFolder}/Domain holds 13 source files", reported);
    }

    public void Dispose() => _folder.Delete(recursive: true);

    private static string Reported(Action rule) => Assert.ThrowsAny<XunitException>(rule).Message;

    private static IServiceProvider NoHost() => throw new InvalidOperationException("These rules read no host.");

    private ArchitectureScope Scope(string root, IReadOnlyList<IModule> modules) => new(root, _folder.FullName, modules, NoHost);

    private ArchitectureScope PlantedTypes() => new(PlantedRoot, _folder.FullName, [], NoHost, [typeof(PlantedBreachTests).Assembly]);

    private void WriteModule() => Write($"{ModuleFolder}/Module/{PlantedModule}/{PlantedModule}.csproj", "<Project />");

    private void Write(string path, string text)
    {
        var file = Path.Combine(_folder.FullName, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }
}

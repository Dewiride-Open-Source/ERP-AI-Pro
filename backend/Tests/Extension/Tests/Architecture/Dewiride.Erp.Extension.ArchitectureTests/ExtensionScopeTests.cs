namespace Dewiride.Erp.Extension.ArchitectureTests;

public sealed class ExtensionScopeTests(ExtensionScope scope) : IClassFixture<ExtensionScope>
{
    [Fact]
    public void Scope_OfTheTree_IsItsOwnModuleAndProgramBesideTheCommunitys()
    {
        Assert.Equal(
            ["Dewiride.Erp.Extension.Host.Api", "Dewiride.Erp.Extension.Modules.Samples.Notebook", "Dewiride.Erp.Extension.Modules.Samples.Notebook.Contracts"],
            scope.Assemblies.Select(assembly => assembly.GetName().Name));
        Assert.Equal(["Samples.Notebook"], scope.Modules.Select(module => $"{module.Descriptor.Domain}.{module.Descriptor.Name}"));
        Assert.True(scope.AllModules.Count > scope.Modules.Count);
        Assert.All(scope.Source.SourceFiles(), file => Assert.StartsWith(scope.Source.Root, file, StringComparison.Ordinal));
        Assert.Contains(scope.Source.SourceFiles(), file => file.EndsWith("NotebookModule.cs", StringComparison.Ordinal));
    }
}

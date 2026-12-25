using System.Reflection;

namespace Dewiride.Erp.ArchitectureRules.Rules;

public class ModuleBoundaryRules(ArchitectureScope scope) : ScopedRules(scope)
{
    private const string KernelAssembly = "Dewiride.Erp.BuildingBlocks.Kernel";

    private static readonly string[] BannedPackages = ["MediatR", "AutoMapper", "FluentAssertions", "Newtonsoft.Json", "Serilog", "NLog", "Swashbuckle.AspNetCore", "Moq", "Microsoft.SemanticKernel"];

    [Fact]
    public void ModuleImplementation_ReferencesOtherModulesOnlyThroughContracts() =>
        AssertNone(References(Scope.ModuleImplementations)
            .Where(pair => Scope.IsHost(pair.Referenced) || (Scope.IsModule(pair.Referenced) && !pair.Referenced.EndsWith(ArchitectureScope.ContractsSuffix, StringComparison.Ordinal)))
            .Select(Describe));

    [Fact]
    public void Contracts_ReferenceOnlyTheKernel() =>
        AssertNone(References(Scope.ModuleAssemblies.Except(Scope.ModuleImplementations))
            .Where(pair => Scope.IsProduct(pair.Referenced) && pair.Referenced != KernelAssembly)
            .Select(Describe));

    [Fact]
    public void BuildingBlocks_NeverReferenceModulesOrHosts() =>
        AssertNone(References(Scope.BuildingBlocks)
            .Where(pair => Scope.IsModule(pair.Referenced) || Scope.IsHost(pair.Referenced))
            .Select(Describe));

    [Fact]
    public void NoAssembly_ReferencesABannedPackage() =>
        AssertNone(References(Scope.Assemblies)
            .Where(pair => BannedPackages.Any(banned => pair.Referenced.Equals(banned, StringComparison.OrdinalIgnoreCase) || pair.Referenced.StartsWith(banned + ".", StringComparison.OrdinalIgnoreCase)))
            .Select(Describe));

    private static IEnumerable<(string Assembly, string Referenced)> References(IEnumerable<Assembly> assemblies) =>
        assemblies.SelectMany(assembly => assembly.GetReferencedAssemblies().Select(reference => (ArchitectureScope.NameOf(assembly), reference.Name!)));

    private static string Describe((string Assembly, string Referenced) reference) => $"{reference.Assembly} -> {reference.Referenced}";
}

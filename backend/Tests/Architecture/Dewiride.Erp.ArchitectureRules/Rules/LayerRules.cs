using System.Text.RegularExpressions;
using ArchUnitNET.Domain;
using ArchUnitNET.Domain.Dependencies;
using ArchUnitNET.Fluent;
using ArchUnitNET.Fluent.Syntax.Elements.Types;
using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Jobs;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using Assembly = System.Reflection.Assembly;

namespace Dewiride.Erp.ArchitectureRules.Rules;

public class LayerRules(ArchitectureScope scope) : ScopedRules(scope)
{
    internal const string ApiCompositionAssembly = "Dewiride.Erp.Host.Composition.Api";

    internal const string AuthenticationAssembly = "Dewiride.Erp.BuildingBlocks.Authentication";

    internal const string CachingAssembly = "Dewiride.Erp.BuildingBlocks.Caching";

    internal const string IdentityWebLibrary = "Microsoft.Identity.Web";

    internal const string KeyVaultKeysLibrary = "Azure.Security.KeyVault.Keys";

    internal const string KeyRingWrappingLibrary = "Azure.Extensions.AspNetCore.DataProtection.Keys";

    internal const string SqlServerCacheLibrary = "Microsoft.Extensions.Caching.SqlServer";

    internal const string StateSetter = "set_" + nameof(EntityEntry.State);

    private const string TestingLibrary = "Dewiride.Erp.Testing";

    internal static readonly IObjectProvider<IType> AzureStorageTypes = Types(true).That().ResideInNamespaceOrBelow("Azure.Storage").As("Azure Storage types");

    internal static readonly IObjectProvider<IType> ChangeRecordType = Types(true).That().HaveFullName(typeof(ChangeRecord).FullName!).As("the change records");

    internal static readonly IObjectProvider<IType> SqlClientTypes = Types(true).That().ResideInNamespaceOrBelow("Microsoft.Data.SqlClient").As("SQL Server driver types");

    internal static readonly IObjectProvider<IType> AdoNetTypes = Types(true).That().ResideInNamespaceMatching(@"^System\.Data\.Common$").As("ADO.NET provider types");

    internal static readonly string[] ContextTypes = ["Microsoft.EntityFrameworkCore.DbContext", "Microsoft.EntityFrameworkCore.DbSet`1"];

    internal static readonly string[] TrackingTypes = [typeof(EntityEntry).FullName!, typeof(EntityEntry<>).FullName!, typeof(ChangeTracker).FullName!];

    internal static readonly string[] RawSqlTypes = ["Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions", "Microsoft.EntityFrameworkCore.RelationalQueryableExtensions"];

    private static readonly IObjectProvider<IType> AspNetCoreTypes = Types(true).That().ResideInNamespaceOrBelow("Microsoft.AspNetCore").As("ASP.NET Core types");

    private static readonly IObjectProvider<IType> EntityFrameworkTypes = Types(true).That().ResideInNamespaceOrBelow("Microsoft.EntityFrameworkCore").As("EF Core types");

    private static readonly IObjectProvider<IType> BlobStorageTypes = Types().That().ResideInNamespaceOrBelow("Dewiride.Erp.BuildingBlocks.Attachments.Storage.Blob").As("blob storage types");

    private static readonly IObjectProvider<IType> PersistenceAndAuditingTypes = Types().That().ResideInNamespaceMatching(@"^Dewiride\.Erp\.BuildingBlocks\.(Persistence|Auditing)(\..*)?$").As("persistence and auditing types");

    private static readonly string[] ChangeTrackerBypasses = ["Update", "UpdateRange", "Attach", "AttachRange"];

    private static readonly string[] TrackingBypasses = [StateSetter, nameof(ChangeTracker.TrackGraph)];

    private static readonly string[] RawSqlMethods = ["ExecuteSql", "SqlQuery", "FromSql", nameof(RelationalDatabaseFacadeExtensions.GetDbConnection)];

    private static readonly Type[] HandlerContracts = [typeof(ICommandHandler<,>), typeof(IQueryHandler<,>)];

    private readonly GivenTypesConjunctionWithDescription _domainTypes = LayerOf(scope, "Domain");

    private readonly GivenTypesConjunctionWithDescription _applicationTypes = LayerOf(scope, "Application");

    private readonly GivenTypesConjunctionWithDescription _endpointTypes = LayerOf(scope, "Endpoints");

    private readonly GivenTypesConjunctionWithDescription _persistenceTypes = LayerOf(scope, "Persistence");

    private readonly GivenTypesConjunctionWithDescription _hostingTypes = LayerOf(scope, "Hosting");

    private readonly GivenTypesConjunctionWithDescription _moduleTypes = Types().That().ResideInNamespaceMatching($@"^{Regex.Escape(scope.ModulesPrefix)}").As("module types");

    private readonly Regex _domainDependencies = new($@"^(System|Dewiride\.Erp\.BuildingBlocks\.(Kernel|SharedKernel)|{Regex.Escape(scope.ModulesPrefix)}.+\.Domain)(\..*)?$");

    // ArchUnit's OnlyDependOn passes over a dependency on a type of an assembly it did not load, such as EF Core's, so the rule reads
    // the dependencies itself.
    [Fact]
    public void Domain_DependsOnlyOnKernelSharedKernelAndSystem() =>
        AssertNone(_domainTypes.GetObjects(Scope.Architecture)
            .SelectMany(type => type.Dependencies.Select(dependency => (Type: type.FullName, dependency.Target)))
            .Where(dependency => !_domainDependencies.IsMatch(dependency.Target.Namespace.FullName))
            .Select(dependency => $"{dependency.Type} depends on {dependency.Target.FullName}")
            .Distinct());

    [Fact]
    public void Application_DoesNotDependOnAspNetCore()
    {
        AssertRule(Types().That().Are(_applicationTypes).Should().NotDependOnAny(AspNetCoreTypes).WithoutRequiringPositiveResults());
    }

    [Fact]
    public void Endpoints_DoNotDependOnEntityFrameworkOrPersistence()
    {
        AssertRule(Types().That().Are(_endpointTypes).Should().NotDependOnAny(EntityFrameworkTypes).AndShould().NotDependOnAny(_persistenceTypes).WithoutRequiringPositiveResults());
    }

    [Fact]
    public void Endpoints_DoNotDependOnDomain()
    {
        AssertRule(Types().That().Are(_endpointTypes).Should().NotDependOnAny(_domainTypes).WithoutRequiringPositiveResults());
    }

    [Fact]
    public void Application_DoesNotDependOnEndpoints()
    {
        AssertRule(Types().That().Are(_applicationTypes).Should().NotDependOnAny(_endpointTypes).WithoutRequiringPositiveResults());
    }

    [Fact]
    public void Persistence_DoesNotDependOnAspNetCoreOrEndpoints()
    {
        AssertRule(Types().That().Are(_persistenceTypes).Should().NotDependOnAny(AspNetCoreTypes).AndShould().NotDependOnAny(_endpointTypes).WithoutRequiringPositiveResults());
    }

    [Fact]
    public void Hosting_DoesNotDependOnAspNetCoreEntityFrameworkOrEndpoints()
    {
        AssertRule(Types().That().Are(_hostingTypes).Should().NotDependOnAny(AspNetCoreTypes).AndShould().NotDependOnAny(EntityFrameworkTypes).AndShould().NotDependOnAny(_endpointTypes).WithoutRequiringPositiveResults());
    }

    [Fact]
    public void AzureStorage_IsReferencedOnlyByTheBlobStorageNamespace()
    {
        AssertRule(Types().That().AreNot(BlobStorageTypes).Should().NotDependOnAny(AzureStorageTypes).WithoutRequiringPositiveResults());
    }

    [Theory]
    [InlineData(IdentityWebLibrary, AuthenticationAssembly)]
    [InlineData(KeyVaultKeysLibrary, AuthenticationAssembly)]
    [InlineData(KeyRingWrappingLibrary, AuthenticationAssembly)]
    [InlineData(SqlServerCacheLibrary, CachingAssembly)]
    public void LibrariesOfOneBuildingBlock_AreReferencedByNoOtherAssembly(string library, string owner) =>
        AssertNone(AssembliesReferencing(library).Where(assembly => assembly != owner).Select(assembly => $"{assembly} -> {library}"));

    [Fact]
    public void ProductAssemblies_NeverReferenceTheTestingLibrary() =>
        AssertNone(AssembliesReferencing(TestingLibrary).Select(assembly => $"{assembly} -> {TestingLibrary}"));

    [Fact]
    public void Handlers_AreSealed() =>
        AssertNone(Scope.Assemblies
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type is { IsClass: true, IsSealed: false } && type.GetInterfaces().Any(contract => contract.IsGenericType && HandlerContracts.Contains(contract.GetGenericTypeDefinition())))
            .Select(type => $"{type.FullName} is a handler and is not sealed"));

    [Fact]
    public void ChangeRecords_AreReferencedOnlyByThePersistenceAndAuditingBuildingBlocks()
    {
        AssertRule(Types().That().AreNot(PersistenceAndAuditingTypes).Should().NotDependOnAny(ChangeRecordType).WithoutRequiringPositiveResults());
    }

    [Fact]
    public void ProductCode_NeverAttachesOrUpdatesEntitiesItDidNotRead() =>
        AssertNone(EntityFrameworkCalls(ContextTypes)
            .Where(call => ChangeTrackerBypasses.Contains(call.Method))
            .Select(call => $"{call.Caller} calls {call.Target}"));

    [Fact]
    public void Modules_NeverSendSqlOfTheirOwn() =>
        AssertNone(RawSqlCalls().Where(call => IsOfAModule(call.Caller)).Select(call => $"{call.Caller} calls {call.Target}"));

    [Fact]
    public void Modules_NeverTrackEntitiesTheyDidNotRead() =>
        AssertNone(EntityFrameworkCalls(TrackingTypes)
            .Where(call => IsOfAModule(call.Caller) && TrackingBypasses.Contains(call.Method))
            .Select(call => $"{call.Caller} calls {call.Target}"));

    [Fact]
    public void Modules_NeverUseTheDatabaseDriver()
    {
        AssertRule(Types().That().Are(_moduleTypes).Should().NotDependOnAny(SqlClientTypes).AndShould().NotDependOnAny(AdoNetTypes).WithoutRequiringPositiveResults());
    }

    [Fact]
    public void JobRunner_IsComposedByTheApiHostAlone() =>
        AssertNone(JobRunnerComposers(Scope.Assemblies).Where(assembly => assembly != ApiCompositionAssembly).Select(assembly => $"{assembly} composes the job runner"));

    internal static List<string> JobRunnerComposers(IEnumerable<Assembly> assemblies)
    {
        var runner = typeof(JobsRegistration).GetMethod(nameof(JobsRegistration.AddErpJobRunner))!;

        return [.. assemblies.Where(assembly => CompiledCalls.AnyTo(runner, assembly)).Select(ArchitectureScope.NameOf)];
    }

    // A library is its assembly of that name and the assemblies named below it, such as Microsoft.Identity.Web.TokenCache.
    internal List<string> AssembliesReferencing(string library) =>
        [.. Scope.Assemblies
            .Where(assembly => assembly.GetReferencedAssemblies().Any(reference => reference.Name == library || reference.Name!.StartsWith($"{library}.", StringComparison.Ordinal)))
            .Select(ArchitectureScope.NameOf)];

    internal List<string> UsersOf(IObjectProvider<IType> types) =>
        [.. Types().That().DependOnAny(types).GetObjects(Scope.Architecture).Select(type => type.FullName)];

    internal IEnumerable<EntityFrameworkCall> RawSqlCalls() =>
        EntityFrameworkCalls(RawSqlTypes).Where(call => RawSqlMethods.Any(prefix => call.Method.StartsWith(prefix, StringComparison.Ordinal)));

    internal IEnumerable<EntityFrameworkCall> EntityFrameworkCalls(IReadOnlyCollection<string> declaringTypes) =>
        Scope.Architecture.Types
            .SelectMany(type => type.Dependencies.OfType<MethodCallDependency>().Select(call => (Caller: type.FullName, call.TargetMember)))
            .Where(call => declaringTypes.Contains(call.TargetMember.DeclaringType.FullName))
            .Select(call => new EntityFrameworkCall(call.Caller, call.TargetMember.DeclaringType.FullName, MethodName(call.TargetMember.Name), call.TargetMember.FullName))
            .Distinct();

    private static GivenTypesConjunctionWithDescription LayerOf(ArchitectureScope scope, string layer) =>
        Types().That().ResideInNamespaceMatching($@"^{Regex.Escape(scope.ModulesPrefix)}.+\.{layer}(\..*)?$").As($"{layer} types");

    private static string MethodName(string member)
    {
        var end = member.IndexOfAny(['(', '<', '`']);

        return end < 0 ? member : member[..end];
    }

    private bool IsOfAModule(string type) => type.StartsWith(Scope.ModulesPrefix, StringComparison.Ordinal);

    private void AssertRule(ArchRule<IType> rule) => AssertNone(rule.Evaluate(Scope.Architecture).Where(result => !result.Passed).Select(result => result.Description));

    internal sealed record EntityFrameworkCall(string Caller, string DeclaringType, string Method, string Target);
}

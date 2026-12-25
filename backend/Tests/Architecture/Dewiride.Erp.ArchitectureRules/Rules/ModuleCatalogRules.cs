using Dewiride.Erp.BuildingBlocks.Endpoints.Authorization;
using Dewiride.Erp.BuildingBlocks.Modules;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Dewiride.Erp.ArchitectureRules.Rules;

public class ModuleCatalogRules(ArchitectureScope scope) : ScopedRules(scope)
{
    private const string RequestsNamespaceSuffix = ".Endpoints.Requests";

    protected static readonly IReadOnlyList<string> PermanentAnonymousRoutes =
    [
        "/healthz/live",
        "/healthz/ready",
        "/api/auth/login",
        "/api/auth/logout",
        "/api/auth/signout-oidc",
        "/openapi/{documentName}.json",
    ];

    private static readonly string[] DevelopmentOnlyRoutePrefixes = ["/scalar"];

    protected static readonly IReadOnlyList<string> SignedInRoutes =
    [
        "GET /api/auth/me",
        "GET /api/auth/session",
        "POST /api/auth/session",
        "GET /api/auth/antiforgery",
        "GET /api/platform/features",
        "GET /api/identity/users/me",
        "GET /api/identity/users/me/photo",
        "PUT /api/identity/users/me/theme",
    ];

    private static readonly string[] GeneratedBaseTypes = ["Microsoft.EntityFrameworkCore.Migrations.Migration", "Microsoft.EntityFrameworkCore.Infrastructure.ModelSnapshot"];

    [Fact]
    public void EveryModuleAssembly_DeclaresExactlyOnePublicModule() =>
        AssertNone(Scope.ModuleImplementations
            .Select(assembly => (Name: ArchitectureScope.NameOf(assembly), Modules: assembly.GetExportedTypes().Count(type => typeof(IModule).IsAssignableFrom(type) && type is { IsAbstract: false })))
            .Where(declared => declared.Modules != 1)
            .Select(declared => $"{declared.Name} declares {declared.Modules} public IModule implementations; expected exactly one."));

    [Fact]
    public void ModuleAssemblies_ExposeOnlyTheModuleClass() =>
        AssertNone(Scope.ModuleImplementations
            .SelectMany(assembly => assembly.GetExportedTypes())
            .Where(type => !typeof(IModule).IsAssignableFrom(type) && !IsGeneratedPersistenceType(type) && !IsRequestRecord(type))
            .Select(type => type.FullName));

    [Fact]
    public void HostCatalog_ListsEveryReferencedModuleExactlyOnce()
    {
        var registered = Scope.Modules.Select(module => ArchitectureScope.NameOf(module.GetType().Assembly)).ToList();
        var built = Scope.ModuleImplementations.Select(ArchitectureScope.NameOf).ToList();

        AssertNone(
        [
            .. built.Except(registered, StringComparer.Ordinal).Select(name => $"{name} is built and missing from the host's module list"),
            .. registered.Except(built, StringComparer.Ordinal).Select(name => $"{name} is in the host's module list and is no module assembly under {Scope.ModulesPrefix}"),
            .. registered.GroupBy(name => name, StringComparer.Ordinal).Where(group => group.Count() > 1).Select(group => $"{group.Key} is in the host's module list {group.Count()} times"),
        ]);
    }

    [Fact]
    public void ModuleDescriptors_FollowTheNamingConventions()
    {
        foreach (var module in Scope.Modules)
        {
            var descriptor = module.Descriptor;
            var expectedAssembly = $"{Scope.ModulesPrefix}{descriptor.Domain}.{descriptor.Name}";
            Assert.Equal(expectedAssembly, module.GetType().Assembly.GetName().Name);
            if (descriptor.Schema is not null)
            {
                Assert.Equal($"{ModuleNames.Snake(descriptor.Domain)}_{ModuleNames.Snake(descriptor.Name)}", descriptor.Schema);
            }

            Assert.Equal($"/{ModuleNames.Kebab(descriptor.Domain)}/{ModuleNames.Kebab(descriptor.Name)}", descriptor.RoutePrefix);
            Assert.Equal($"Erp.Modules.{descriptor.Domain}.{descriptor.Name}", descriptor.FeatureFlag);
            Assert.All(descriptor.Permissions, p => Assert.Matches("^[a-z][a-z0-9-]*(\\.[a-z][a-z0-9-]*){3}$", p.Name));
            Assert.All(descriptor.Permissions, p => Assert.StartsWith(descriptor.PermissionPrefix, p.Name, StringComparison.Ordinal));
            Assert.All(descriptor.Capabilities, c => Assert.Matches("^[A-Z][A-Za-z0-9]*$", c.Name));
            Assert.Equal(descriptor.Capabilities.Count, descriptor.Capabilities.Select(c => c.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        }
    }

    [Fact]
    public void ModuleDescriptors_DescribeEveryPermissionInOneSentence() =>
        Assert.All(Scope.Modules.SelectMany(module => module.Descriptor.Permissions), permission => Assert.Matches(@"\A[A-Z][^.!?\r\n]*\.\z", permission.Description));

    // The roles page names each permission by its description alone, so no two of the host's modules describe theirs alike.
    [Fact]
    public void ModuleDescriptors_DescribeNoTwoPermissionsAlike() =>
        AssertNone(Scope.AllModules
            .SelectMany(module => module.Descriptor.Permissions)
            .GroupBy(permission => permission.Description, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => $"\"{group.Key}\": {string.Join(", ", group.Select(permission => permission.Name))}"));

    [Fact]
    public void FallbackPolicy_Always_RequiresAnAuthenticatedUserOfAnyScheme()
    {
        var fallback = Scope.Services.GetRequiredService<IOptions<AuthorizationOptions>>().Value.FallbackPolicy;

        Assert.NotNull(fallback);
        Assert.IsType<DenyAnonymousAuthorizationRequirement>(Assert.Single(fallback.Requirements));
        Assert.Empty(fallback.AuthenticationSchemes);
    }

    [Fact]
    public void AnonymousEndpoints_AreOnThePermanentList()
    {
        var offenders = AnonymousRoutes()
            .Where(route => !PermanentAnonymousRoutes.Contains(route, StringComparer.Ordinal))
            .Where(route => !DevelopmentOnlyRoutePrefixes.Any(prefix => route.StartsWith(prefix, StringComparison.Ordinal)))
            .ToList();

        AssertNone(offenders);
    }

    [Fact]
    public void Endpoints_NeverDisableTheAntiforgeryCheck()
    {
        var disabled = Scope.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAntiforgeryMetadata>() is { RequiresValidation: false })
            .Select(endpoint => endpoint.RoutePattern.RawText)
            .ToList();

        AssertNone(disabled);
    }

    [Fact]
    public void AnonymousRouteLists_NameOnlyRoutesThatAreMappedAndAnonymous()
    {
        var anonymous = AnonymousRoutes();

        var stale = PermanentAnonymousRoutes
            .Where(route => !anonymous.Contains(route, StringComparer.Ordinal))
            .Concat(DevelopmentOnlyRoutePrefixes.Where(prefix => !anonymous.Any(route => route.StartsWith(prefix, StringComparison.Ordinal))))
            .ToList();

        AssertNone(stale);
    }

    [Fact]
    public void SignedInEndpointsWithoutAPermission_AreOnTheSignedInList()
    {
        var offenders = SignedInRoutesWithoutAPermission().Where(route => !SignedInRoutes.Contains(route, StringComparer.Ordinal)).ToList();

        AssertNone(offenders);
    }

    [Fact]
    public void SignedInRouteList_NamesOnlyRoutesThatAreMappedWithoutAPermission()
    {
        var signedIn = SignedInRoutesWithoutAPermission();

        var stale = SignedInRoutes.Where(route => !signedIn.Contains(route, StringComparer.Ordinal)).ToList();

        AssertNone(stale);
    }

    [Fact]
    public void PermissionEndpoints_NeverAllowAnonymousCallers()
    {
        var anonymous = RouteEndpoints()
            .Where(endpoint => endpoint.Metadata.GetMetadata<PermissionMetadata>() is not null && endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(RouteOf)
            .ToList();

        AssertNone(anonymous);
    }

    [Fact]
    public void PermissionEndpoints_RequireOnlyPermissionsAModuleDeclares()
    {
        var catalog = Scope.Services.GetRequiredService<PermissionCatalog>();

        var undeclared = RouteEndpoints()
            .Select(endpoint => endpoint.Metadata.GetMetadata<PermissionMetadata>()?.Permission)
            .OfType<string>()
            .Where(permission => !catalog.Contains(permission))
            .ToList();

        AssertNone(undeclared);
    }

    private static bool IsGeneratedPersistenceType(Type type)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (GeneratedBaseTypes.Contains(current.FullName, StringComparer.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsRequestRecord(Type type) =>
        type.Namespace is { } ns && ns.EndsWith(RequestsNamespaceSuffix, StringComparison.Ordinal);

    private static string RouteOf(RouteEndpoint endpoint) =>
        endpoint.RoutePattern.RawText!.Length > 1 ? endpoint.RoutePattern.RawText!.TrimEnd('/') : endpoint.RoutePattern.RawText!;

    private List<string> AnonymousRoutes() =>
        RouteEndpoints()
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(RouteOf)
            .Distinct(StringComparer.Ordinal)
            .ToList();

    private List<string> SignedInRoutesWithoutAPermission() =>
        RouteEndpoints()
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null && endpoint.Metadata.GetMetadata<PermissionMetadata>() is null)
            .SelectMany(endpoint => (endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["*"]).Select(method => $"{method} {RouteOf(endpoint)}"))
            .Distinct(StringComparer.Ordinal)
            .ToList();

    private List<RouteEndpoint> RouteEndpoints() => [.. Scope.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()];
}

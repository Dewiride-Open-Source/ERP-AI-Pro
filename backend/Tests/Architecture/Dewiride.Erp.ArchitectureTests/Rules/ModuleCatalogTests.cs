using Dewiride.Erp.BuildingBlocks.Endpoints.Authorization;
using Dewiride.Erp.BuildingBlocks.Modules;
using Dewiride.Erp.Testing;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.Extensions.Options;
using HostModules = Dewiride.Erp.Host.Composition.Modules;

namespace Dewiride.Erp.ArchitectureTests.Rules;

public sealed class ModuleCatalogTests : IClassFixture<ErpApiFactory>
{
    private static readonly string[] PermanentAnonymousRoutes =
    [
        "/healthz/live",
        "/healthz/ready",
        "/api/auth/login",
        "/api/auth/logout",
        "/api/auth/signout-oidc",
        "/openapi/{documentName}.json",
    ];

    private static readonly string[] DevelopmentOnlyRoutePrefixes = ["/scalar"];

    private static readonly string[] SignedInRoutes =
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

    private const string RequestsNamespaceSuffix = ".Endpoints.Requests";

    private readonly ErpApiFactory _factory;

    public ModuleCatalogTests(ErpApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public void EveryModuleAssembly_DeclaresExactlyOnePublicModule()
    {
        foreach (var assembly in ErpAssemblies.ModuleImplementations)
        {
            var modules = assembly.GetExportedTypes().Where(t => typeof(IModule).IsAssignableFrom(t) && t is { IsAbstract: false }).ToList();
            Assert.True(modules.Count == 1, $"{assembly.GetName().Name} declares {modules.Count} public IModule implementations; expected exactly one.");
        }
    }

    [Fact]
    public void ModuleAssemblies_ExposeOnlyTheModuleClass()
    {
        var violations = ErpAssemblies.ModuleImplementations
            .SelectMany(a => a.GetExportedTypes())
            .Where(t => !typeof(IModule).IsAssignableFrom(t) && !IsGeneratedPersistenceType(t) && !IsRequestRecord(t))
            .Select(t => t.FullName)
            .ToList();

        Assert.Empty(violations);
    }

    [Fact]
    public void HostCatalog_ListsEveryReferencedModuleExactlyOnce()
    {
        var registered = HostModules.All.Select(m => m.GetType().Assembly.GetName().Name).OrderBy(n => n, StringComparer.Ordinal).ToList();
        var referenced = ErpAssemblies.ModuleImplementations.Select(a => a.GetName().Name).OrderBy(n => n, StringComparer.Ordinal).ToList();

        Assert.Equal(referenced, registered);
        Assert.Equal(registered.Count, registered.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void ModuleDescriptors_FollowTheNamingConventions()
    {
        foreach (var module in HostModules.All)
        {
            var descriptor = module.Descriptor;
            var expectedAssembly = $"{ErpAssemblies.ModulesPrefix}{descriptor.Domain}.{descriptor.Name}";
            Assert.Equal(expectedAssembly, module.GetType().Assembly.GetName().Name);
            if (descriptor.Schema is not null)
            {
                Assert.Equal($"{Snake(descriptor.Domain)}_{Snake(descriptor.Name)}", descriptor.Schema);
            }

            Assert.Equal($"/{Kebab(descriptor.Domain)}/{Kebab(descriptor.Name)}", descriptor.RoutePrefix);
            Assert.Equal($"Erp.Modules.{descriptor.Domain}.{descriptor.Name}", descriptor.FeatureFlag);
            Assert.All(descriptor.Permissions, p => Assert.Matches("^[a-z][a-z0-9-]*(\\.[a-z][a-z0-9-]*){3}$", p.Name));
            Assert.All(descriptor.Permissions, p => Assert.StartsWith(descriptor.PermissionPrefix, p.Name, StringComparison.Ordinal));
            Assert.All(descriptor.Capabilities, c => Assert.Matches("^[A-Z][A-Za-z0-9]*$", c.Name));
            Assert.Equal(descriptor.Capabilities.Count, descriptor.Capabilities.Select(c => c.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        }
    }

    [Fact]
    public void ModuleDescriptors_DescribeEveryPermissionInOneSentence()
    {
        var permissions = HostModules.All.SelectMany(module => module.Descriptor.Permissions).ToList();

        Assert.NotEmpty(permissions);
        Assert.All(permissions, permission => Assert.Matches(@"\A[A-Z][^.!?\r\n]*\.\z", permission.Description));
    }

    [Fact]
    public void ModuleDescriptors_DescribeNoTwoPermissionsAlike()
    {
        var alike = HostModules.All
            .SelectMany(module => module.Descriptor.Permissions)
            .GroupBy(permission => permission.Description, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => $"\"{group.Key}\": {string.Join(", ", group.Select(permission => permission.Name))}")
            .ToList();

        Assert.Empty(alike);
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

    internal static string Kebab(string pascal) => System.Text.RegularExpressions.Regex.Replace(pascal, "(?<=[a-z0-9])(?=[A-Z])", "-").ToLowerInvariant();

    private static string Snake(string pascal) => System.Text.RegularExpressions.Regex.Replace(pascal, "(?<=[a-z0-9])(?=[A-Z])", "_").ToLowerInvariant();

    [Fact]
    public void FallbackPolicy_Always_RequiresAnAuthenticatedUserOfAnyScheme()
    {
        var fallback = _factory.Services.GetRequiredService<IOptions<AuthorizationOptions>>().Value.FallbackPolicy;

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

        Assert.Empty(offenders);
    }

    [Fact]
    public void Endpoints_NeverDisableTheAntiforgeryCheck()
    {
        var disabled = _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAntiforgeryMetadata>() is { RequiresValidation: false })
            .Select(endpoint => endpoint.RoutePattern.RawText)
            .ToList();

        Assert.Empty(disabled);
    }

    [Fact]
    public void AnonymousRouteLists_NameOnlyRoutesThatAreMappedAndAnonymous()
    {
        var anonymous = AnonymousRoutes();

        var stale = PermanentAnonymousRoutes
            .Where(route => !anonymous.Contains(route, StringComparer.Ordinal))
            .Concat(DevelopmentOnlyRoutePrefixes.Where(prefix => !anonymous.Any(route => route.StartsWith(prefix, StringComparison.Ordinal))))
            .ToList();

        Assert.Empty(stale);
    }

    [Fact]
    public void SignedInEndpointsWithoutAPermission_AreOnTheSignedInList()
    {
        var offenders = SignedInRoutesWithoutAPermission().Where(route => !SignedInRoutes.Contains(route, StringComparer.Ordinal)).ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public void SignedInRouteList_NamesOnlyRoutesThatAreMappedWithoutAPermission()
    {
        var signedIn = SignedInRoutesWithoutAPermission();

        var stale = SignedInRoutes.Where(route => !signedIn.Contains(route, StringComparer.Ordinal)).ToList();

        Assert.Empty(stale);
    }

    [Fact]
    public void PermissionEndpoints_NeverAllowAnonymousCallers()
    {
        var anonymous = RouteEndpoints()
            .Where(endpoint => endpoint.Metadata.GetMetadata<PermissionMetadata>() is not null && endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(RouteOf)
            .ToList();

        Assert.Empty(anonymous);
    }

    [Fact]
    public void PermissionEndpoints_RequireOnlyPermissionsAModuleDeclares()
    {
        var catalog = _factory.Services.GetRequiredService<PermissionCatalog>();

        var undeclared = RouteEndpoints()
            .Select(endpoint => endpoint.Metadata.GetMetadata<PermissionMetadata>()?.Permission)
            .OfType<string>()
            .Where(permission => !catalog.Contains(permission))
            .ToList();

        Assert.Empty(undeclared);
    }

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

    private List<RouteEndpoint> RouteEndpoints() => [.. _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()];

    private static string RouteOf(RouteEndpoint endpoint) =>
        endpoint.RoutePattern.RawText!.Length > 1 ? endpoint.RoutePattern.RawText!.TrimEnd('/') : endpoint.RoutePattern.RawText!;
}

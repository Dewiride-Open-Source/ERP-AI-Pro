using Dewiride.Erp.BuildingBlocks.Approvals.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.IntegrationEvents.Persistence;
using Dewiride.Erp.BuildingBlocks.Numbering.Domain;
using Dewiride.Erp.BuildingBlocks.Persistence;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.BuildingBlocks.Persistence.Catalog;
using Dewiride.Erp.BuildingBlocks.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;

namespace Dewiride.Erp.ArchitectureRules.Rules.Persistence;

public class PersistenceRules(ArchitectureScope scope) : ScopedRules(scope)
{
    private const string PersistenceNamespaceSuffix = ".Persistence";

    private static readonly HashSet<Type> SharedEntityTypes =
        [typeof(ChangeRecord), typeof(OutboxMessage), typeof(ProcessedMessage), typeof(NumberSeries), typeof(NumberSeriesYear), typeof(ApprovalRequest), typeof(ApprovalStep), typeof(EmailMessage)];

    [Fact]
    public void ModuleDbContexts_DeriveFromModuleDbContextInsideThePersistenceNamespace()
    {
        var violations = Scope.ModuleImplementations
            .SelectMany(a => a.GetTypes())
            .Where(t => typeof(DbContext).IsAssignableFrom(t) && t is { IsAbstract: false })
            .Where(t => !typeof(ModuleDbContext).IsAssignableFrom(t) || t.Namespace != t.Assembly.GetName().Name + PersistenceNamespaceSuffix)
            .Select(t => t.FullName)
            .ToList();

        AssertNone(violations);
    }

    [Fact]
    public void CatalogueContexts_MapOnlyEntityTypesFromTheirOwnAssemblyAndTheSharedTables()
    {
        using var scope = Scope.Services.CreateScope();

        var violations = Catalogue().Registrations
            .SelectMany(registration => ForeignEntityTypes(((DbContext)scope.ServiceProvider.GetRequiredService(registration.ContextType)).Model, registration.ContextType))
            .ToList();

        AssertNone(violations);
    }

    [Fact]
    public void ModuleContexts_UseTheSchemaOfTheirDescriptor()
    {
        using var scope = Scope.Services.CreateScope();
        var registrations = Catalogue().Registrations;

        foreach (var module in Scope.Modules.Where(m => m.Descriptor.Schema is not null))
        {
            var registration = Assert.Single(registrations, r => r.ContextType.Assembly == module.GetType().Assembly);
            var context = (ModuleDbContext)scope.ServiceProvider.GetRequiredService(registration.ContextType);
            Assert.Equal(module.Descriptor.Schema, registration.Schema);
            Assert.Equal(module.Descriptor.Schema, context.Schema);
            Assert.Equal(module.Descriptor.Schema, context.Model.GetDefaultSchema());
        }
    }

    [Fact]
    public void CatalogueContexts_StronglyTypedIdProperties_UseTheConverter()
    {
        using var scope = Scope.Services.CreateScope();
        var violations = new List<string>();

        foreach (var registration in Catalogue().Registrations)
        {
            var context = (DbContext)scope.ServiceProvider.GetRequiredService(registration.ContextType);
            violations.AddRange(context.Model.GetEntityTypes()
                .SelectMany(e => e.GetProperties())
                .Where(p => StronglyTypedIdTypes.IsStronglyTypedId(Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType))
                .Where(p => p.GetValueConverter()?.GetType().GetGenericTypeDefinition() != typeof(StronglyTypedIdConverter<>))
                .Select(p => $"{p.DeclaringType.DisplayName()}.{p.Name}"));
        }

        AssertNone(violations);
    }

    internal static List<string> ForeignEntityTypes(IModel model, Type contextType) =>
        [.. model.GetEntityTypes()
            .Where(e => e.ClrType.Assembly != contextType.Assembly && !SharedEntityTypes.Contains(e.ClrType))
            .Select(e => $"{contextType.Name} maps {e.DisplayName()} from {e.ClrType.Assembly.GetName().Name}")];

    private DbContextCatalog Catalogue() => Scope.Services.GetRequiredService<DbContextCatalog>();
}

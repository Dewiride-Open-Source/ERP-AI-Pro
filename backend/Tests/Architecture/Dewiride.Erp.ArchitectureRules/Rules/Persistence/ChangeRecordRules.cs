using System.Reflection;
using Dewiride.Erp.BuildingBlocks.Attachments.Records;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.IntegrationEvents.Persistence;
using Dewiride.Erp.BuildingBlocks.Kernel.Domain;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.BuildingBlocks.Persistence.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;

namespace Dewiride.Erp.ArchitectureRules.Rules.Persistence;

public class ChangeRecordRules(ArchitectureScope scope) : ScopedRules(scope)
{
    // Messages on their way out, whose rows only move from waiting to passed on or sent.
    private static readonly HashSet<Type> UnrecordedByDesign = [typeof(OutboxMessage), typeof(EmailMessage)];

    [Fact]
    public void CatalogueContexts_MapTheChangeRecordsExcludedFromTheirMigrationsUnlessTheyOwnTheAuditSchema()
    {
        var owners = new List<string>();

        foreach (var (registration, model) in CatalogueModels(designTime: true))
        {
            var records = model.FindEntityType(typeof(ChangeRecord));
            Assert.True(records is not null, $"{registration.ContextType.Name} maps no change records");
            Assert.Equal(ChangeRecordMapping.Schema, records.GetSchema());
            Assert.Equal(ChangeRecordMapping.Table, records.GetTableName());
            Assert.Equal(registration.Schema != ChangeRecordMapping.Schema, records.IsTableExcludedFromMigrations());
            if (!records.IsTableExcludedFromMigrations())
            {
                owners.Add(registration.ContextType.Name);
            }
        }

        Assert.Single(owners);
    }

    [Fact]
    public void ModuleContexts_MapOnlyAuditableOrAppendOnlyEntityTypesBesidesTheOutboxAndTheEmails() =>
        AssertNone(CatalogueModels()
            .Where(pair => Scope.ModuleImplementations.Contains(pair.Registration.ContextType.Assembly))
            .SelectMany(pair => UnrecordedEntityTypes(pair.Model, pair.Registration.ContextType)));

    [Fact]
    public void RecordedEntityTypes_MeetEveryRuleOfTheCapture()
    {
        var violations = CatalogueModels()
            .SelectMany(pair => pair.Model.GetEntityTypes())
            .SelectMany(RecordedEntityTypes.ProblemsOf)
            .ToList();

        Assert.NotEmpty(RecordedTypes());
        AssertNone(violations);
    }

    [Fact]
    public void ChangeKeys_NameOneRecordedTypeEach()
    {
        var recorded = RecordedTypes();

        Assert.NotEmpty(recorded);
        AssertNone(SharedKeys(recorded.Select(pair => pair.EntityType)));
    }

    [Fact]
    public void ModuleChangeKeys_BeginWithTheirModulesPermissionPrefix() =>
        AssertNone(Scope.Modules.SelectMany(module => KeysOutside(RecordedTypesOf(module.GetType().Assembly), module.Descriptor.PermissionPrefix)));

    [Fact]
    public void RecordNames_NameOnlyRecordedTypesAndEachTypeOnce()
    {
        using var scope = Scope.Services.CreateScope();
        var names = scope.ServiceProvider.GetServices<IRecordNames>().ToList();

        Assert.NotEmpty(names.SelectMany(registration => registration.EntityTypes));
        AssertNone(NamingProblems(RecordedKeys(), names));
    }

    [Fact]
    public void References_NameARecordedType() => AssertNone(UnknownReferences(RecordedKeys(), RecordedTypes().Select(pair => pair.EntityType)));

    [Fact]
    public void RecordFiles_AreKeptOnceForARecordedTypeByTheModuleItBelongsTo()
    {
        using var scope = Scope.Services.CreateScope();

        AssertNone(KeepingProblems(RecordedKeys(), KeepersIn(scope)));
    }

    internal static List<string> SharedKeys(IEnumerable<IEntityType> recordedTypes) =>
        [.. recordedTypes
            .GroupBy(entityType => RecordedEntityTypes.KeyOf(entityType)!, StringComparer.Ordinal)
            .Where(group => group.Select(entityType => entityType.GetRootType().ClrType).Distinct().Count() > 1)
            .Select(group => $"{group.Key} names {string.Join(" and ", group.Select(entityType => entityType.DisplayName()))}")];

    internal static List<string> KeysOutside(IEnumerable<IEntityType> recordedTypes, string permissionPrefix) =>
        [.. recordedTypes
            .Select(entityType => (EntityType: entityType, Key: RecordedEntityTypes.KeyOf(entityType)!))
            .Where(pair => !pair.Key.StartsWith(permissionPrefix, StringComparison.Ordinal))
            .Select(pair => $"{pair.EntityType.DisplayName()} records its changes as {pair.Key}, outside {permissionPrefix}")];

    internal static List<string> NamingProblems(HashSet<string> recordedKeys, IEnumerable<IRecordNames> names)
    {
        var named = names.SelectMany(registration => registration.EntityTypes.Select(key => (Names: registration.GetType().Name, Key: key))).ToList();

        return
        [
            .. named.Where(pair => !recordedKeys.Contains(pair.Key)).Select(pair => $"{pair.Names} names {pair.Key}, which no recorded type declares"),
            .. named.GroupBy(pair => pair.Key, StringComparer.Ordinal).Where(group => group.Count() > 1).Select(group => $"{group.Key} is named by {string.Join(" and ", group.Select(pair => pair.Names))}"),
        ];
    }

    internal static List<string> UnknownReferences(HashSet<string> recordedKeys, IEnumerable<IEntityType> recordedTypes) =>
        [.. recordedTypes
            .SelectMany(entityType => entityType.GetFlattenedProperties().Select(property => (EntityType: entityType, Property: property, Key: RecordedEntityTypes.ReferencedKeyOf(property))))
            .Where(reference => reference.Key is { } key && !recordedKeys.Contains(key))
            .Select(reference => $"{reference.EntityType.DisplayName()}.{reference.Property.Name} references {reference.Key}, which no recorded type declares")];

    internal static List<string> KeepingProblems(HashSet<string> recordedKeys, IReadOnlyCollection<(IRecordFiles Keeper, string? PermissionPrefix)> keepers) =>
        [
            .. keepers.Where(pair => !recordedKeys.Contains(pair.Keeper.RecordType)).Select(pair => $"{pair.Keeper.GetType().Name} keeps the files of {pair.Keeper.RecordType}, which no recorded type declares"),
            .. keepers
                .Where(pair => pair.PermissionPrefix is null || !pair.Keeper.RecordType.StartsWith(pair.PermissionPrefix, StringComparison.Ordinal))
                .Select(pair => $"{pair.Keeper.GetType().Name} keeps the files of {pair.Keeper.RecordType}, outside {pair.PermissionPrefix ?? "every module"}"),
            .. keepers
                .GroupBy(pair => pair.Keeper.RecordType, StringComparer.Ordinal)
                .Where(group => group.Count() > 1)
                .Select(group => $"The files of {group.Key} are kept by {string.Join(" and ", group.Select(pair => pair.Keeper.GetType().Name))}"),
        ];

    internal static List<string> UnrecordedEntityTypes(IModel model, Type contextType) =>
        [.. model.GetEntityTypes()
            .Where(entityType => !typeof(IAuditable).IsAssignableFrom(entityType.ClrType) && !typeof(IAppendOnly).IsAssignableFrom(entityType.ClrType) && !UnrecordedByDesign.Contains(entityType.ClrType))
            .Select(entityType => $"{contextType.Name} maps {entityType.DisplayName()}, which is neither auditable nor append-only")];

    // A module's change keys are those of its own types: a type a building block lends every context, such as the numbering's or the
    // approvals', keeps the key of its building block's module.
    internal static List<IEntityType> OwnedBy(IEnumerable<IEntityType> recordedTypes, Assembly assembly) =>
        [.. recordedTypes.Where(entityType => entityType.ClrType.Assembly == assembly)];

    internal static IEnumerable<IEntityType> RecordedTypesOf(DbContext context) => context.Model.GetEntityTypes().Where(RecordedEntityTypes.IsRecorded);

    // The recorded types of the module in its own context.
    internal List<IEntityType> RecordedTypesOf(Assembly module) =>
        OwnedBy(RecordedTypes().Where(pair => pair.Registration.ContextType.Assembly == module).Select(pair => pair.EntityType), module);

    internal List<(IRecordFiles Keeper, string? PermissionPrefix)> KeepersIn(IServiceScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        return [.. scope.ServiceProvider.GetServices<IRecordFiles>()
            .Select(keeper => (keeper, Scope.ModuleOf(keeper.GetType().Assembly)?.Descriptor.PermissionPrefix))];
    }

    private HashSet<string> RecordedKeys() => RecordedTypes().Select(pair => RecordedEntityTypes.KeyOf(pair.EntityType)!).ToHashSet(StringComparer.Ordinal);

    private List<(DbContextRegistration Registration, IEntityType EntityType)> RecordedTypes() =>
        [.. CatalogueModels()
            .SelectMany(pair => pair.Model.GetEntityTypes().Select(entityType => (pair.Registration, EntityType: entityType)))
            .Where(pair => RecordedEntityTypes.IsRecorded(pair.EntityType))];

    private List<(DbContextRegistration Registration, IModel Model)> CatalogueModels(bool designTime = false)
    {
        using var scope = Scope.Services.CreateScope();
        var models = new List<(DbContextRegistration Registration, IModel Model)>();
        foreach (var registration in Scope.Services.GetRequiredService<DbContextCatalog>().Registrations)
        {
            var context = (DbContext)scope.ServiceProvider.GetRequiredService(registration.ContextType);
            models.Add((registration, designTime ? context.GetService<IDesignTimeModel>().Model : context.Model));
        }

        return models;
    }
}

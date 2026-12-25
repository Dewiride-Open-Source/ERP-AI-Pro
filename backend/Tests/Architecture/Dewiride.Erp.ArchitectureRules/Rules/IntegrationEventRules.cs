using System.Reflection;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Dewiride.Erp.BuildingBlocks.IntegrationEvents.Events;
using Dewiride.Erp.BuildingBlocks.IntegrationEvents.Persistence;
using Dewiride.Erp.BuildingBlocks.IntegrationEvents.Publishing;
using Dewiride.Erp.BuildingBlocks.IntegrationEvents.Subscribing;
using Dewiride.Erp.BuildingBlocks.Kernel.Events;
using Dewiride.Erp.BuildingBlocks.Persistence.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;

namespace Dewiride.Erp.ArchitectureRules.Rules;

// An event's members are those its serializer writes, read from the serializer's own contract, so a member the serializer includes
// without being a public property is checked too.
public partial class IntegrationEventRules(ArchitectureScope scope) : ScopedRules(scope)
{
    private static readonly Type[] PlainValueTypes = [typeof(Guid), typeof(bool), typeof(int), typeof(DateOnly), typeof(DateTimeOffset)];

    private static readonly string[] ProcessedKey = [nameof(ProcessedMessage.EventId), nameof(ProcessedMessage.Subscriber)];

    [Fact]
    public void Events_AreSealedRecordsOfContractsNamedUniquelyUnderTheirModuleWithPlainMembers()
    {
        var events = ProductTypes().Where(IsEvent).ToList();

        AssertNone(EventProblems(events, PermissionPrefixOfContracts, IsInContractsAssembly));
        AssertNone(SharedNames(events));
    }

    [Fact]
    public void Subscribers_AreSealedClassesOfIntegrationConsumers()
    {
        AssertNone(SubscriberProblems(ProductTypes().Where(IsSubscriber)));
    }

    [Fact]
    public void Publishers_AreClassesOfIntegrationPublishers()
    {
        AssertNone(PublisherProblems(ProductTypes().Where(IsPublisher)));
    }

    [Fact]
    public void Subscriptions_OfTheApiHost_RecordWhatTheyHandleInTheirModulesContext()
    {
        using var scope = Scope.Services.CreateScope();
        var catalog = Scope.Services.GetRequiredService<DbContextCatalog>();
        var handlers = Scope.Services.GetRequiredService<IntegrationEventCatalog>().Subscriptions.Select(subscription => subscription.HandlerType);

        AssertNone(UnrecordedSubscriptions(handlers, assembly => catalog.OwnedBy(assembly) is { } owned ? ((DbContext)scope.ServiceProvider.GetRequiredService(owned.ContextType)).Model : null));
    }

    [Fact]
    public void Tables_OfEveryCatalogueContext_AreMappedAsTheirConfigurationsSay()
    {
        using var scope = Scope.Services.CreateScope();
        var problems = Scope.Services.GetRequiredService<DbContextCatalog>().Registrations
            .SelectMany(registration => TableProblems(((DbContext)scope.ServiceProvider.GetRequiredService(registration.ContextType)).Model, registration.Schema))
            .ToList();

        AssertNone(problems);
    }

    internal static bool IsSubscriber(Type type) =>
        type is { IsClass: true, IsAbstract: false } && type.GetInterfaces().Any(contract => contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IIntegrationEventHandler<>));

    internal static bool IsPublisher(Type type) =>
        type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).Any(constructor => constructor.GetParameters().Any(parameter => parameter.ParameterType == typeof(IIntegrationEventPublisher)));

    internal static bool IsInContractsAssembly(Type type) => type.Assembly.GetName().Name!.EndsWith(ArchitectureScope.ContractsSuffix, StringComparison.Ordinal);

    internal static List<string> EventProblems(IEnumerable<Type> events, Func<Type, string?> prefixOf, Func<Type, bool> inContractsAssembly)
    {
        var problems = new List<string>();
        foreach (var type in events)
        {
            if (!type.IsVisible || !type.IsSealed || type.GetMethod("<Clone>$") is null)
            {
                problems.Add($"{type.FullName} is not a public sealed record");
            }

            if (!inContractsAssembly(type))
            {
                problems.Add($"{type.FullName} is not declared in a module's Contracts");
            }

            if (!(type.Namespace?.EndsWith(".Events", StringComparison.Ordinal) ?? false))
            {
                problems.Add($"{type.FullName} is not in an Events namespace");
            }

            var name = NameOf(type);
            if (!IntegrationEventNames.IsWellFormed(name))
            {
                problems.Add($"{type.FullName} is named '{name}', which is not three lower-case kebab segments");
            }
            else if (prefixOf(type) is not { } prefix || !name!.StartsWith(prefix, StringComparison.Ordinal))
            {
                problems.Add($"{type.FullName} is named '{name}', outside its module's prefix");
            }

            if (name is not null && VersionSuffix().IsMatch(name))
            {
                problems.Add($"{type.FullName} is named '{name}', a version instead of a meaning");
            }

            problems.AddRange(MemberProblems(type));
        }

        return problems;
    }

    internal static List<string> SharedNames(IEnumerable<Type> events) =>
        [.. events.GroupBy(NameOf, StringComparer.Ordinal).Where(group => group.Count() > 1).Select(group => group.Key!)];

    internal static List<string> SubscriberProblems(IEnumerable<Type> subscribers) =>
        [.. subscribers
            .Where(type => !type.IsSealed || !(type.Namespace?.EndsWith(".Integration.Consumers", StringComparison.Ordinal) ?? false))
            .Select(type => $"{type.FullName} is not a sealed class of an Integration.Consumers namespace")];

    internal static List<string> PublisherProblems(IEnumerable<Type> publishers) =>
        [.. publishers
            .Where(type => !(type.Namespace?.EndsWith(".Integration.Publishers", StringComparison.Ordinal) ?? false))
            .Select(type => $"{type.FullName} publishes integration events outside an Integration.Publishers namespace")];

    internal static List<string> UnrecordedSubscriptions(IEnumerable<Type> handlers, Func<Assembly, IModel?> modelOf) =>
        [.. handlers
            .Where(handler => modelOf(handler.Assembly)?.FindEntityType(typeof(ProcessedMessage)) is null)
            .Select(handler => $"{handler.FullName} belongs to {handler.Assembly.GetName().Name}, whose context maps no {nameof(ProcessedMessage)}")];

    internal static List<string> TableProblems(IModel model, string schema)
    {
        var problems = new List<string>();
        if (model.FindEntityType(typeof(OutboxMessage)) is { } outbox)
        {
            if ((outbox.GetTableName(), outbox.GetSchema()) != (OutboxMessageConfiguration.TableName, schema))
            {
                problems.Add($"{outbox.GetSchema()}.{outbox.GetTableName()} is not {schema}.{OutboxMessageConfiguration.TableName}");
            }

            if (outbox.FindProperty(nameof(OutboxMessage.Payload))?.GetColumnType() != "json")
            {
                problems.Add($"{schema}'s outbox keeps its payload outside a json column");
            }

            if (outbox.GetIndexes().Count(index => index.GetFilter() is not null) != 2)
            {
                problems.Add($"{schema}'s outbox has not the two filtered indexes of its configuration");
            }
        }

        if (model.FindEntityType(typeof(ProcessedMessage)) is { } processed
            && ((processed.GetTableName(), processed.GetSchema()) != (ProcessedMessageConfiguration.TableName, schema) || !processed.FindPrimaryKey()!.Properties.Select(property => property.Name).SequenceEqual(ProcessedKey)))
        {
            problems.Add($"{processed.GetSchema()}.{processed.GetTableName()} is not {schema}.{ProcessedMessageConfiguration.TableName} keyed by event and subscriber");
        }

        return problems;
    }

    private static bool IsEvent(Type type) => type is { IsInterface: false, IsAbstract: false } && typeof(IIntegrationEvent).IsAssignableFrom(type);

    private static string? NameOf(Type eventType) => eventType.GetProperty(nameof(IIntegrationEvent.Name), BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as string;

    private static IEnumerable<string> MemberProblems(Type type)
    {
        if (type.GetCustomAttribute<JsonConverterAttribute>() is not null)
        {
            yield return $"{type.FullName} names a converter of its own, which can write anything";
            yield break;
        }

        foreach (var property in IntegrationEventSerializer.Options.GetTypeInfo(type).Properties)
        {
            var member = (property.AttributeProvider as MemberInfo)?.Name ?? property.Name;
            if (property.IsExtensionData)
            {
                yield return $"{type.FullName}.{member} keeps members its type does not declare, which an event does not carry";
            }
            else if (property.CustomConverter is not null)
            {
                yield return $"{type.FullName}.{member} names a converter of its own, which can write anything";
            }
            else if (!IsPlainMember(property.PropertyType))
            {
                yield return $"{type.FullName}.{member} is a {property.PropertyType.Name}, which an event does not carry";
            }
        }
    }

    private static bool IsPlainMember(Type type) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IReadOnlyList<>) ? IsPlainValue(type.GetGenericArguments()[0]) : IsPlainValue(type);

    private static bool IsPlainValue(Type type)
    {
        var value = Nullable.GetUnderlyingType(type) ?? type;

        return PlainValueTypes.Contains(value) || (value.IsEnum && (IsInContractsAssembly(value) || value.Assembly == typeof(IIntegrationEvent).Assembly));
    }

    [GeneratedRegex(@"(^|[.-])v[0-9]+($|[.-])")]
    private static partial Regex VersionSuffix();

    private IEnumerable<Type> ProductTypes() => Scope.Assemblies.SelectMany(assembly => assembly.GetTypes());

    private string? PermissionPrefixOfContracts(Type type) =>
        Scope.AllModules.SingleOrDefault(module => type.Assembly.GetName().Name == module.GetType().Assembly.GetName().Name + ArchitectureScope.ContractsSuffix)?.Descriptor.PermissionPrefix;
}

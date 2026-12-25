using Dewiride.Erp.BuildingBlocks.Kernel.Domain;

namespace Dewiride.Erp.ArchitectureRules.Rules;

public class AggregateRules(ArchitectureScope scope) : ScopedRules(scope)
{
    [Fact]
    public void AggregateRoots_AreAuditableUnlessTheyAreAppendOnly() =>
        AssertNone(AggregateRoots()
            .Where(type => !typeof(IAuditable).IsAssignableFrom(type) && !typeof(IAppendOnly).IsAssignableFrom(type))
            .Select(type => type.FullName));

    internal List<Type> AggregateRoots() =>
        [.. Scope.Assemblies
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type is { IsClass: true, IsAbstract: false } && IsAggregateRoot(type))];

    private static bool IsAggregateRoot(Type type)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(AggregateRoot<>))
            {
                return true;
            }
        }

        return false;
    }
}

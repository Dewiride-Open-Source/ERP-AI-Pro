using Microsoft.EntityFrameworkCore.Metadata;

namespace Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes.Capture;

internal sealed record RecordedProperty(IProperty Property, string Path, ChangeValueKind Kind, string? References)
{
    public IReadOnlyList<IComplexProperty> OptionalValuesAround { get; } = [.. ValuesAround(Property).Where(value => value.IsNullable).Reverse()];

    private static IEnumerable<IComplexProperty> ValuesAround(IProperty property)
    {
        for (var type = property.DeclaringType; type is IComplexType { ComplexProperty: var value }; type = value.DeclaringType)
        {
            yield return value;
        }
    }
}

using Microsoft.EntityFrameworkCore.Metadata;

namespace Dewiride.Erp.BuildingBlocks.Persistence.Protection;

internal sealed class ProtectedProperties
{
    private const string CacheAnnotation = "Erp:FieldProtection:Properties";

    private readonly ILookup<string, IReadOnlyProperty> _byName;

    internal ProtectedProperties(IReadOnlyModel model) =>
        _byName = model.GetEntityTypes()
            .SelectMany(entityType => entityType.GetDeclaredProperties())
            .Where(property => ProtectedPropertyConventions.PurposeOf(property) is not null)
            .ToLookup(property => property.Name, StringComparer.Ordinal);

    public bool IsEmpty => _byName.Count == 0;

    public static ProtectedProperties Of(IModel model) =>
        model.GetOrAddRuntimeAnnotationValue(CacheAnnotation, static source => new ProtectedProperties(source!), model);

    // A query may read a property through a base type, a derived type or an interface of its entity.
    public IReadOnlyProperty? Find(Type type, string name) =>
        _byName[name].FirstOrDefault(property => property.DeclaringType.ClrType.IsAssignableTo(type) || type.IsAssignableTo(property.DeclaringType.ClrType));
}

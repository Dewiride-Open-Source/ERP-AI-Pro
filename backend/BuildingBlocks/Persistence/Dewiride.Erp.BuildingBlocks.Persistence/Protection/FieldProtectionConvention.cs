using Dewiride.Erp.BuildingBlocks.Encryption.Fields;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

namespace Dewiride.Erp.BuildingBlocks.Persistence.Protection;

// A finalizing convention sees the model once everything is configured, so a property that a context marks after its call of
// ModuleDbContext.OnModelCreating is protected and checked like the others.
internal sealed class FieldProtectionConvention(IFieldProtector? protector) : IModelFinalizingConvention
{
    public void ProcessModelFinalizing(IConventionModelBuilder modelBuilder, IConventionContext<IConventionModelBuilder> context)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        foreach (var property in modelBuilder.Metadata.GetEntityTypes().SelectMany(entityType => entityType.GetDeclaredProperties()).ToList())
        {
            if (ProtectedPropertyConventions.PurposeOf(property) is { } purpose)
            {
                Protect(property, purpose);
            }
        }

        RefuseComparingQueryFilters(modelBuilder.Metadata);
    }

    private void Protect(IConventionProperty property, string purpose)
    {
        var name = ProtectedPropertyConventions.NameOf(property);
        if (property.IsKey() || property.IsForeignKey() || property.IsIndex() || property.IsConcurrencyToken)
        {
            throw new InvalidOperationException($"{name} cannot be protected because it is part of a key, a foreign key or an index or is a concurrency token; the same value is stored differently every time it is protected.");
        }

        if (property.GetMaxLength() is not { } maxCharacters)
        {
            throw new InvalidOperationException($"{name} is protected and needs a maximum length, which decides the size of its column.");
        }

        if (protector is null)
        {
            throw new InvalidOperationException($"{name} is protected, so its context must pass the {nameof(IFieldProtector)} it is given to the constructor of {nameof(ModuleDbContext)}.");
        }

        // What the configuration says about the length and the type of the column is about the text. The size of what is stored
        // depends on the key's id too, and SQL Server fills a column of a fixed length up with zero bytes, which would make the
        // value unreadable.
        property.SetValueConverter(new ProtectedTextConverter(protector, purpose));
        property.SetMaxLength(FieldProtectorTextExtensions.MaxProtectedLength(maxCharacters));
        property.SetIsFixedLength(null);
        property.SetColumnType(null);
    }

    // EF Core adds the query filters after the interceptors have seen a query, so ProtectedPropertyQueryGuard never meets them.
    private static void RefuseComparingQueryFilters(IReadOnlyModel model)
    {
        var properties = new ProtectedProperties(model);
        if (properties.IsEmpty)
        {
            return;
        }

        foreach (var filter in model.GetEntityTypes().SelectMany(entityType => entityType.GetDeclaredQueryFilters()))
        {
            if (filter.Expression is { } expression)
            {
                new ProtectedPropertyQueryVisitor(properties).Check(expression);
            }
        }
    }
}

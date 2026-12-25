using System.Text.RegularExpressions;
using Dewiride.Erp.BuildingBlocks.Encryption.Fields;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dewiride.Erp.BuildingBlocks.Persistence.Protection;

// A purpose is part of what authenticates every stored value of its column, so it never follows a class or column name: renaming
// one needs a data migration that protects the values again. It is four lower-case kebab segments,
// <domain>.<module>.<feature>.<property>, the first two of a module's type being the module's permission prefix.
public static partial class ProtectedPropertyConventions
{
    internal const string PurposeAnnotation = "Erp:FieldProtection:Purpose";

    public static PropertyBuilder<TProperty> IsProtected<TProperty>(this PropertyBuilder<TProperty> builder, string purpose)
    {
        ArgumentNullException.ThrowIfNull(builder);
        if (typeof(TProperty) != typeof(string))
        {
            throw new InvalidOperationException($"{NameOf(builder.Metadata)} cannot be protected because it is not a string.");
        }

        if (!IsWellFormedPurpose(purpose))
        {
            throw new ArgumentException($"The purpose '{purpose}' of {NameOf(builder.Metadata)} must be four lower-case kebab segments, <domain>.<module>.<feature>.<property>.", nameof(purpose));
        }

        builder.HasAnnotation(PurposeAnnotation, purpose);

        return builder;
    }

    public static bool IsWellFormedPurpose(string? purpose) => purpose is not null && PurposePattern().IsMatch(purpose);

    public static string? PurposeOf(IReadOnlyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);

        return property.FindAnnotation(PurposeAnnotation)?.Value as string;
    }

    internal static ModelBuilder ApplyFieldProtection(this ModelBuilder modelBuilder, IFieldProtector? protector)
    {
        foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(entityType => entityType.GetDeclaredProperties()).ToList())
        {
            if (PurposeOf(property) is not { } purpose)
            {
                continue;
            }

            if (property.IsKey() || property.IsForeignKey() || property.IsIndex() || property.IsConcurrencyToken)
            {
                throw new InvalidOperationException($"{NameOf(property)} cannot be protected because it is part of a key, a foreign key or an index or is a concurrency token; the same value is stored differently every time it is protected.");
            }

            if (property.GetMaxLength() is not { } maxCharacters)
            {
                throw new InvalidOperationException($"{NameOf(property)} is protected and needs a maximum length, which decides the size of its column.");
            }

            if (protector is null)
            {
                throw new InvalidOperationException($"{NameOf(property)} is protected, so its context must pass the {nameof(IFieldProtector)} it is given to the constructor of {nameof(ModuleDbContext)}.");
            }

            property.SetValueConverter(new ProtectedTextConverter(protector, purpose));
            property.SetMaxLength(FieldProtectorTextExtensions.MaxProtectedLength(maxCharacters));
        }

        RefuseComparingQueryFilters(modelBuilder.Model);

        return modelBuilder;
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

    internal static string NameOf(IReadOnlyProperty property) => $"{property.DeclaringType.DisplayName()}.{property.Name}";

    // \z rather than $, which would also match before a trailing line feed.
    [GeneratedRegex(@"^[a-z][a-z0-9]*(-[a-z0-9]+)*(\.[a-z][a-z0-9]*(-[a-z0-9]+)*){3}\z")]
    private static partial Regex PurposePattern();
}

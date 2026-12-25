using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dewiride.Erp.BuildingBlocks.Persistence.Protection;

// A purpose is four lower-case kebab segments, <domain>.<module>.<feature>.<property>, the first two of a module's type being the
// module's permission prefix. It is part of what authenticates every stored value of its column, so it follows no class or column
// name and never changes once a value is stored under it: a property opens under one purpose, and a migration has no key.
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

        if (builder.Metadata.DeclaringType is not IReadOnlyEntityType)
        {
            throw new InvalidOperationException($"{NameOf(builder.Metadata)} cannot be protected because it belongs to a complex type; only a property of an entity itself can be.");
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

    internal static string NameOf(IReadOnlyProperty property) => $"{property.DeclaringType.DisplayName()}.{property.Name}";

    // \z rather than $, which would also match before a trailing line feed.
    [GeneratedRegex(@"^[a-z][a-z0-9]*(-[a-z0-9]+)*(\.[a-z][a-z0-9]*(-[a-z0-9]+)*){3}\z")]
    private static partial Regex PurposePattern();
}

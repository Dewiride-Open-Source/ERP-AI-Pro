using System.Reflection;
using System.Text.RegularExpressions;
using Dewiride.Erp.BuildingBlocks.Persistence.Catalog;
using Dewiride.Erp.BuildingBlocks.Persistence.Protection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;

namespace Dewiride.Erp.ArchitectureRules.Rules.Persistence;

// A purpose names one column, because a value opens in every column of its purpose.
public partial class FieldProtectionRules(ArchitectureScope scope) : ScopedRules(scope)
{
    private static readonly Type[] TypesThatHoldAnIdentityNumber = [typeof(string), typeof(int), typeof(uint), typeof(long), typeof(ulong), typeof(decimal), typeof(double)];

    [Fact]
    public void Purposes_NameOnePropertyEach() => AssertNone(SharedPurposes(MappedProperties().Select(pair => pair.Property)));

    [Fact]
    public void ModulePurposes_BeginWithTheirModulesPermissionPrefix() =>
        AssertNone(Scope.Modules.SelectMany(module => PurposesOutside(
            MappedProperties().Where(pair => pair.ContextType.Assembly == module.GetType().Assembly).Select(pair => pair.Property), module.GetType().Assembly, module.Descriptor.PermissionPrefix)));

    [Fact]
    public void PropertiesNamedAfterAnIdentityNumber_AreProtected() => AssertNone(ReadableIdentityNumbers(MappedProperties().Select(pair => pair.Property)));

    internal static IEnumerable<IProperty> PropertiesOf(DbContext context) => context.Model.GetEntityTypes().SelectMany(entityType => entityType.GetFlattenedProperties());

    internal static List<string> SharedPurposes(IEnumerable<IProperty> properties) =>
        [.. properties
            .Where(property => ProtectedPropertyConventions.PurposeOf(property) is not null)
            .GroupBy(property => ProtectedPropertyConventions.PurposeOf(property)!, StringComparer.Ordinal)
            .Select(group => (Purpose: group.Key, Names: group.Select(NameOf).Distinct(StringComparer.Ordinal).ToList()))
            .Where(shared => shared.Names.Count > 1)
            .Select(shared => $"{shared.Purpose} protects {string.Join(" and ", shared.Names)}")];

    internal static List<string> PurposesOutside(IEnumerable<IProperty> properties, Assembly assembly, string permissionPrefix) =>
        [.. properties
            .Where(property => property.DeclaringType.ClrType.Assembly == assembly)
            .Where(property => ProtectedPropertyConventions.PurposeOf(property) is { } purpose && !purpose.StartsWith(permissionPrefix, StringComparison.Ordinal))
            .Select(property => $"{NameOf(property)} is protected as {ProtectedPropertyConventions.PurposeOf(property)}, outside {permissionPrefix}")
            .Distinct(StringComparer.Ordinal)];

    internal static List<string> ReadableIdentityNumbers(IEnumerable<IProperty> properties) =>
        [.. properties
            .Where(property => IdentityNumberPattern().IsMatch(property.Name) && TypesThatHoldAnIdentityNumber.Contains(StoredTypeOf(property)))
            .Select(property => $"{NameOf(property)} would be readable in the database; keep it as text protected with IsProtected")
            .Distinct(StringComparer.Ordinal)];

    private static Type StoredTypeOf(IProperty property)
    {
        var type = property.GetValueConverter()?.ProviderClrType ?? property.ClrType;

        return Nullable.GetUnderlyingType(type) ?? type;
    }

    private static string NameOf(IProperty property) => $"{property.DeclaringType.ClrType.FullName}.{property.Name}";

    private List<(Type ContextType, IProperty Property)> MappedProperties()
    {
        using var scope = Scope.Services.CreateScope();

        return [.. Scope.Services.GetRequiredService<DbContextCatalog>().Registrations
            .SelectMany(registration => PropertiesOf((DbContext)scope.ServiceProvider.GetRequiredService(registration.ContextType)).Select(property => (registration.ContextType, property)))];
    }

    // The words of a Pascal-case name: Pan, EmployeePan, PanNumber, AadhaarNumber, BankAccountNumber, but not Company or Span.
    [GeneratedRegex("(?<![A-Z])(Pan|PAN|Aadhaar|Aadhar|AccountNumber)(?![a-z])")]
    private static partial Regex IdentityNumberPattern();
}

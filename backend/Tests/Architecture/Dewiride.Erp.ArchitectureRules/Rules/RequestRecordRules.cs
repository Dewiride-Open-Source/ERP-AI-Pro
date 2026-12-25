using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Validation;

namespace Dewiride.Erp.ArchitectureRules.Rules;

public class RequestRecordRules(ArchitectureScope scope) : ScopedRules(scope)
{
    private const string RequestsNamespaceSuffix = ".Endpoints.Requests";

    internal IReadOnlyList<Type> RequestRecords { get; } =
        [.. scope.ModuleImplementations.Concat(scope.BuildingBlocks)
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.Namespace is { } ns && ns.EndsWith(RequestsNamespaceSuffix, StringComparison.Ordinal))
            .Where(type => !type.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false))];

    [Fact]
    public void RequestRecords_Always_ArePublicSealedRecords()
    {
        var violations = RequestRecords
            .Where(type => !type.IsPublic || !type.IsSealed || type.GetMethod("<Clone>$") is null)
            .Select(type => type.FullName)
            .ToList();

        AssertNone(violations);
    }

    [Fact]
    public void RequestRecords_Always_TargetTheirAttributesAtTheProperty()
    {
        var violations = RequestRecords
            .SelectMany(type => type.GetConstructors().SelectMany(constructor => constructor.GetParameters()))
            .SelectMany(parameter => parameter.GetCustomAttributes().Where(IsContractAttribute).Select(attribute => $"{parameter.Member.DeclaringType!.FullName}({parameter.Name}): [{attribute.GetType().Name}]"))
            .ToList();

        AssertNone(violations);
    }

    [Fact]
    public void RequestRecords_WithValidationRules_AreKnownToTheValidationPipeline()
    {
        var options = Scope.Services.GetRequiredService<IOptions<ValidationOptions>>().Value;

        var unknown = RequestRecords
            .Where(HasValidationRules)
            .Where(type => !options.TryGetValidatableTypeInfo(type, out _))
            .Select(type => type.FullName)
            .ToList();

        AssertNone(unknown);
    }

    private static bool HasValidationRules(Type type) =>
        typeof(IValidatableObject).IsAssignableFrom(type)
        || type.GetProperties().Any(property => property.IsDefined(typeof(ValidationAttribute), inherit: true));

    private static bool IsContractAttribute(Attribute attribute) =>
        attribute is ValidationAttribute or DescriptionAttribute
        || attribute.GetType().Namespace?.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal) == true;
}

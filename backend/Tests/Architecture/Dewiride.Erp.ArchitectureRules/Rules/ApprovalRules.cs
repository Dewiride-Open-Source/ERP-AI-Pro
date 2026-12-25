using System.Text.RegularExpressions;
using Dewiride.Erp.BuildingBlocks.Approvals.Definitions;
using Dewiride.Erp.BuildingBlocks.Approvals.Domain;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.BuildingBlocks.Persistence.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;

namespace Dewiride.Erp.ArchitectureRules.Rules;

// A kind of approval is its module's: its key and the record it approves are the module's, its requests are saved in the one context
// the module owns, which maps the approval tables, and its outcome handler is a sealed class of the module's Integration folder that
// a scope of the API host builds, as a decision builds it.
public partial class ApprovalRules(ArchitectureScope scope) : ScopedRules(scope)
{
    [Fact]
    public void Kinds_OfTheApiHost_AreEachTheirModulesAndSavedInTheirModulesContext()
    {
        using var scope = Scope.Services.CreateScope();
        var catalog = Scope.Services.GetRequiredService<DbContextCatalog>();
        var kinds = Scope.Services.GetRequiredService<ApprovalKindCatalog>().Kinds;

        var problems = KindProblems(
            kinds,
            handler => Scope.ModuleOf(handler.Assembly)?.Descriptor.PermissionPrefix,
            handler => catalog.OwnedBy(handler.Assembly)?.ContextType,
            context => ((DbContext)scope.ServiceProvider.GetRequiredService(context)).Model);

        AssertNone(problems);
    }

    [Fact]
    public async Task Handlers_OfTheApiHostsKinds_CanEachBeBuiltInAScopeOfTheApiHost()
    {
        var kinds = Scope.Services.GetRequiredService<ApprovalKindCatalog>().Kinds;

        AssertNone(await ActivationProblemsAsync(kinds.Select(registration => registration.HandlerType)));
    }

    internal static List<string> KindProblems(IEnumerable<ApprovalKindRegistration> kinds, Func<Type, string?> prefixOf, Func<Type, Type?> contextOf, Func<Type, IModel?> modelOf)
    {
        var problems = new List<string>();
        foreach (var (kind, contextType, handlerType) in kinds)
        {
            if (prefixOf(handlerType) is not { } prefix || !kind.Key.StartsWith(prefix, StringComparison.Ordinal))
            {
                problems.Add($"The approval kind {kind.Key} is outside its module's prefix");
            }

            if (!OneSentence().IsMatch(kind.Description))
            {
                problems.Add($"The approval kind {kind.Key} is not described in one sentence");
            }

            if (contextOf(handlerType) != contextType)
            {
                problems.Add($"The approval kind {kind.Key} saves its requests in {contextType.Name}, not in the context its module owns");
            }

            var model = modelOf(contextType);
            if (model?.FindEntityType(typeof(ApprovalRequest)) is null || model.FindEntityType(typeof(ApprovalStep)) is null)
            {
                problems.Add($"{contextType.Name} maps no approvals, so the requests of {kind.Key} have nowhere to be saved");
            }

            if (model is null || !model.GetEntityTypes().Any(entity => entity.ClrType.Assembly == handlerType.Assembly && RecordedEntityTypes.IsRecorded(entity) && RecordedEntityTypes.KeyOf(entity) == kind.SubjectType))
            {
                problems.Add($"The approval kind {kind.Key} approves {kind.SubjectType}, which its module records as no type");
            }

            if (!handlerType.IsSealed || !(handlerType.Namespace?.EndsWith(".Integration", StringComparison.Ordinal) ?? false))
            {
                problems.Add($"{handlerType.FullName} is not a sealed class of an Integration namespace");
            }
        }

        return problems;
    }

    internal async Task<List<string>> ActivationProblemsAsync(IEnumerable<Type> handlers)
    {
        var problems = new List<string>();
        foreach (var handler in handlers)
        {
            await using var scope = Scope.Services.CreateAsyncScope();
            try
            {
                var built = ActivatorUtilities.CreateFactory(handler, Type.EmptyTypes)(scope.ServiceProvider, null);
                if (built is IAsyncDisposable asyncDisposable)
                {
                    await asyncDisposable.DisposeAsync();
                }
                else if (built is IDisposable disposable)
                {
                    disposable.Dispose();
                }
            }
            catch (InvalidOperationException exception)
            {
                problems.Add($"{handler.FullName}: {exception.Message}");
            }
        }

        return problems;
    }

    [GeneratedRegex(@"\A[A-Z][^.!?\r\n]*\.\z")]
    private static partial Regex OneSentence();
}

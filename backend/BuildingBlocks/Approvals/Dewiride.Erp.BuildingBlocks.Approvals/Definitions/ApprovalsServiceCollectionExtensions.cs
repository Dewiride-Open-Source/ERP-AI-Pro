using Dewiride.Erp.BuildingBlocks.Approvals.Outcomes;
using Dewiride.Erp.BuildingBlocks.Approvals.Routing;
using Dewiride.Erp.BuildingBlocks.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Dewiride.Erp.BuildingBlocks.Approvals.Definitions;

// A kind names the context its requests are saved in, the module's own, which maps the approval tables and commits the record
// they approve, and the handler that moves that record when a request is decided, which is created for each decision and never
// registered. One module of a host may replace where every request goes; a second replacement is refused, because whichever came
// last would decide in silence who approves.
public static class ApprovalsServiceCollectionExtensions
{
    public static IServiceCollection AddApprovalKind<TContext, THandler>(this IServiceCollection services, ApprovalKind kind)
        where TContext : ModuleDbContext
        where THandler : class, IApprovalOutcomeHandler
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(kind);

        kind.EnsureValid();
        if (typeof(THandler).IsAbstract)
        {
            throw new ArgumentException($"The approval kind {kind.Key} names {typeof(THandler).Name}, which is abstract; name the sealed handler that is created for each decision.");
        }

        var declared = services
            .Where(descriptor => descriptor.ServiceType == typeof(ApprovalKindRegistration) && !descriptor.IsKeyedService)
            .Select(descriptor => descriptor.ImplementationInstance)
            .OfType<ApprovalKindRegistration>()
            .Any(registration => string.Equals(registration.Kind.Key, kind.Key, StringComparison.Ordinal));
        if (declared)
        {
            throw new InvalidOperationException($"The approval kind {kind.Key} is declared more than once.");
        }

        services.AddSingleton(new ApprovalKindRegistration(kind, typeof(TContext), typeof(THandler)));

        return services;
    }

    public static IServiceCollection ReplaceApprovalRouting<TRouting>(this IServiceCollection services)
        where TRouting : class, IApprovalRouting
    {
        ArgumentNullException.ThrowIfNull(services);

        var replaced = services.FirstOrDefault(descriptor => descriptor.ServiceType == typeof(IApprovalRouting) && !descriptor.IsKeyedService && descriptor.ImplementationType != typeof(DeclaredStepsRouting));
        if (replaced is not null)
        {
            throw new InvalidOperationException($"{typeof(TRouting).Name} replaces the approval routing that {replaced.ImplementationType?.Name ?? "another module"} already replaced; one module of a host decides where its requests go.");
        }

        return services.Replace(ServiceDescriptor.Scoped<IApprovalRouting, TRouting>());
    }
}

using Dewiride.Erp.BuildingBlocks.Encryption.Fields;
using Dewiride.Erp.BuildingBlocks.Encryption.Keys;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Dewiride.Erp.BuildingBlocks.Encryption;

public static class FieldProtectionRegistration
{
    public static IHostApplicationBuilder AddErpFieldProtection(this IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddErpFieldProtectionCore();
        builder.Services.AddHostedService<FieldProtectionStartupCheck>();

        return builder;
    }

    // Reads no key until a value is protected or opened, so what composes the persistence without starting a host needs none.
    public static IServiceCollection AddErpFieldProtectionCore(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        if (services.Any(descriptor => descriptor.ServiceType == typeof(IFieldProtector)))
        {
            return services;
        }

        services.AddOptions<FieldProtectionOptions>().BindConfiguration(FieldProtectionOptions.SectionName);
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<FieldProtectionOptions>, FieldProtectionOptionsValidator>());
        services.AddSingleton<KeyRing<FieldProtectionOptions>>();
        services.AddSingleton<IFieldProtector, FieldProtector>();

        return services;
    }
}

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Dewiride.Erp.BuildingBlocks.Persistence.Migrations;

public static class CodeMigrationRegistrationExtensions
{
    // The schema names the context the migration is handed, which may belong to another module or building block.
    public static IServiceCollection AddCodeMigration<TMigration>(this IServiceCollection services, string id, string schema)
        where TMigration : class, ICodeMigration
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddScoped<TMigration>();
        services.AddSingleton(new CodeMigrationRegistration(typeof(TMigration), id, schema));

        return services;
    }
}

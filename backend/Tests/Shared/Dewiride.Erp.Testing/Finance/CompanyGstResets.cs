using Dewiride.Erp.BuildingBlocks.Persistence.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Dewiride.Erp.Testing.Finance;

// The company has one GST registration, which no person ever removes, so a test that needs the company without one removes it with
// its letters of undertaking. The module keeps its context to itself, so the rows go by the names of their tables.
public static class CompanyGstResets
{
    private const string Schema = "finance_core";

    public static async Task ResetAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(services);

        await using var scope = services.CreateAsyncScope();
        var registration = scope.ServiceProvider.GetRequiredService<DbContextCatalog>().Registrations.Single(candidate => string.Equals(candidate.Schema, Schema, StringComparison.Ordinal));
        var context = (DbContext)scope.ServiceProvider.GetRequiredService(registration.ContextType);
        await context.Database
            .ExecuteSqlAsync($"DELETE FROM finance_core.LettersOfUndertaking; DELETE FROM finance_core.GstRegistrations;", cancellationToken)
            .ConfigureAwait(false);
    }
}

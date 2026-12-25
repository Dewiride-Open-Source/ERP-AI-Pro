using Dewiride.Erp.BuildingBlocks.Encryption.Fields;
using Dewiride.Erp.BuildingBlocks.Persistence;
using Dewiride.Erp.BuildingBlocks.Persistence.Options;
using Dewiride.Erp.Testing.Encryption;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Persistence.Sample;

public sealed class SampleDbContextDesignTimeFactory : IDesignTimeDbContextFactory<SampleDbContext>
{
    private static readonly IFieldProtector Protector = TestFieldProtection.CreateProtector(TestFieldProtection.EncryptionKey);

    public SampleDbContext CreateDbContext(string[] args) => Create(DatabaseProvider.SqlServer);

    public static SampleDbContext Create(DatabaseProvider provider) => new(Options(provider), Protector);

    private static DbContextOptions<SampleDbContext> Options(DatabaseProvider provider)
    {
        var builder = new DbContextOptionsBuilder<SampleDbContext>();
        ModuleDbContextRegistration.Configure(builder, new DatabaseOptions { Provider = provider }, SampleDbContext.SchemaName);

        // Every test host and fixture in the process builds its own EF Core internal service provider, which EF Core reports
        // as an error past twenty unless the warning is only logged, as it is for the API test hosts.
        builder.ConfigureWarnings(warnings => warnings.Log(CoreEventId.ManyServiceProvidersCreatedWarning));

        return builder.Options;
    }
}

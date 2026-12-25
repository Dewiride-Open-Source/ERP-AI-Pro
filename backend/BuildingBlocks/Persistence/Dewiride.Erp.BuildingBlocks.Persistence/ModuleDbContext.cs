using Dewiride.Erp.BuildingBlocks.Encryption.Fields;
using Dewiride.Erp.BuildingBlocks.Kernel.Domain;
using Dewiride.Erp.BuildingBlocks.Kernel.Monetary;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.BuildingBlocks.Persistence.Conventions;
using Dewiride.Erp.BuildingBlocks.Persistence.Protection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Dewiride.Erp.BuildingBlocks.Persistence;

public abstract class ModuleDbContext : DbContext
{
    public const int MoneyPrecision = 19;

    public const int MoneyScale = 4;

    protected ModuleDbContext(DbContextOptions options, string schema, IFieldProtector? protector = null)
        : base(options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(schema);

        Schema = schema;
        Protector = protector;
        ChangeTracker.CascadeDeleteTiming = CascadeTiming.OnSaveChanges;
    }

    public string Schema { get; }

    internal IFieldProtector? Protector { get; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        ArgumentNullException.ThrowIfNull(optionsBuilder);

        if (Protector is not null)
        {
            optionsBuilder.ReplaceService<IModelCacheKeyFactory, ProtectedModelCacheKeyFactory>();
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);

        configurationBuilder.Properties<decimal>().HavePrecision(MoneyPrecision, MoneyScale);
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<UtcDateTimeOffsetConverter>();
        configurationBuilder.Properties<Currency>().HaveConversion<CurrencyConverter>().HaveMaxLength(Currency.CodeLength).AreUnicode(false).AreFixedLength();
        configurationBuilder.ComplexProperties<Money>();
        configurationBuilder.IgnoreAny<IDomainEvent>();
        foreach (var idType in StronglyTypedIdTypes.In(GetType().Assembly))
        {
            configurationBuilder.Properties(idType).HaveConversion(typeof(StronglyTypedIdConverter<>).MakeGenericType(idType));
        }

        configurationBuilder.Conventions.Add(_ => new FieldProtectionConvention(Protector));
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(GetType().Assembly);
        modelBuilder.MapChangeRecords(ownsTable: string.Equals(Schema, ChangeRecordMapping.Schema, StringComparison.Ordinal));
        modelBuilder.ApplySoftDelete().ApplyRowVersion();
    }
}

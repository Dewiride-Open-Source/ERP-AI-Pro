using System.Security.Cryptography;
using Dewiride.Erp.BuildingBlocks.Encryption;
using Dewiride.Erp.BuildingBlocks.Encryption.Fields;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Dewiride.Erp.Testing.Encryption;

public static class TestFieldProtection
{
    public const string EncryptionKeyKey = $"{FieldProtectionOptions.SectionName}:{nameof(FieldProtectionOptions.EncryptionKey)}";

    public const string RetiredEncryptionKeysKey = $"{FieldProtectionOptions.SectionName}:{nameof(FieldProtectionOptions.RetiredEncryptionKeys)}";

    // One key per test process: every host of the process shares its test database, so what one host protected must open for every
    // other.
    public static string EncryptionKey { get; } = NewKey("test");

    public static string NewKey(string id) => $"{id}:{Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))}";

    public static IFieldProtector CreateProtector(string encryptionKey, string? retiredEncryptionKeys = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [EncryptionKeyKey] = encryptionKey, [RetiredEncryptionKeysKey] = retiredEncryptionKeys })
            .Build());
        services.AddErpFieldProtectionCore();

        return services.BuildServiceProvider().GetRequiredService<IFieldProtector>();
    }
}

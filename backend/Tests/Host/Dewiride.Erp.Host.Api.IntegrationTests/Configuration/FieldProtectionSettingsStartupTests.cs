using System.Security.Cryptography;
using Dewiride.Erp.BuildingBlocks.Configuration.Sources;
using Dewiride.Erp.BuildingBlocks.Encryption.Fields;
using Dewiride.Erp.Host.Composition;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Blob;
using Dewiride.Erp.Testing.Encryption;
using Dewiride.Erp.Testing.Sql;
using Microsoft.Extensions.Options;
using HostModules = Dewiride.Erp.Host.Composition.Modules;

namespace Dewiride.Erp.Host.Api.IntegrationTests.Configuration;

public sealed class FieldProtectionSettingsStartupTests
{
    [Fact]
    public async Task StartAsync_WithoutEncryptionKey_FailsNamingTheSetting()
    {
        var failure = await StartAsync(encryptionKey: null);

        Assert.Equal(typeof(FieldProtectionOptions), failure.OptionsType);
        Assert.Contains($"{TestFieldProtection.EncryptionKeyKey} is required", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task StartAsync_WithAKeyOfAnotherLength_FailsNamingTheSettingAndNeverTheKey()
    {
        var material = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));

        var failure = await StartAsync($"startup:{material}");

        Assert.Equal(typeof(FieldProtectionOptions), failure.OptionsType);
        Assert.Contains(TestFieldProtection.EncryptionKeyKey, failure.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(material, failure.ToString(), StringComparison.Ordinal);
    }

    private static async Task<OptionsValidationException> StartAsync(string? encryptionKey)
    {
        var builder = Microsoft.Extensions.Hosting.Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings
        {
            ApplicationName = typeof(Program).Assembly.GetName().Name,
            EnvironmentName = Environments.Production,
        });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            [ErpConfigurationSourceResolver.SourceSetting] = ErpConfigurationSourceResolver.InMemorySource,
            [ErpApiFactory.DatabaseConnectionKey] = SqlTestDatabase.Current.ConnectionString,
            [ErpApiFactory.AttachmentsEmulatorHostKey] = BlobTestContainer.Current.EmulatorHost,
            [ErpApiFactory.AttachmentsContainerNameKey] = BlobTestContainer.Current.ContainerName,
            [ErpApiFactory.AttachmentsEncryptionKeyKey] = $"startup:{Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))}",
            [TestFieldProtection.EncryptionKeyKey] = encryptionKey,
        });
        builder.AddErpPlatform(typeof(Program).Assembly, HostModules.All);
        using var host = builder.Build();

        return await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync(TestContext.Current.CancellationToken));
    }
}

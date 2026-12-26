using System.Security.Cryptography;
using Dewiride.Erp.BuildingBlocks.Encryption.Keys;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Dewiride.Erp.BuildingBlocks.Encryption.Fields;

// The key is read here, when the API starts, instead of with ValidateOnStart: the migrator composes the same services and runs
// those validators but never starts its host, so it needs a key only when one of its code migrations or seeders uses it.
internal sealed partial class FieldProtectionStartupCheck(IFieldProtector protector, KeyRing<FieldProtectionOptions> keys, ILogger<FieldProtectionStartupCheck> logger) : IHostedService
{
    private const string Purpose = "platform.field-protection.startup.probe";

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var keyId = keys.Current.Id;
        var probe = RandomNumberGenerator.GetBytes(EncryptionKey.MaterialLength);
        if (!protector.Unprotect(protector.Protect(probe, Purpose), Purpose).AsSpan().SequenceEqual(probe))
        {
            throw new FieldProtectionException($"A value protected with key '{keyId}' does not open to itself.");
        }

        LogReady(logger, keyId);

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(Level = LogLevel.Information, Message = "Field protection ready with encryption key {KeyId}")]
    private static partial void LogReady(ILogger logger, string keyId);
}

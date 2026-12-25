namespace Dewiride.Erp.BuildingBlocks.Encryption.Keys;

// Where a set of encryption keys is configured, for the messages that tell an operator which setting is wrong.
internal sealed class EncryptionKeySource(string sectionName, string subject)
{
    public string Subject { get; } = subject;

    public string CurrentSetting { get; } = $"{sectionName}:{nameof(IEncryptionKeySettings.EncryptionKey)}";

    public string RetiredSetting { get; } = $"{sectionName}:{nameof(IEncryptionKeySettings.RetiredEncryptionKeys)}";

    public string SecretName => CurrentSetting.Replace(":", "--", StringComparison.Ordinal);

    public string EnvironmentVariable => CurrentSetting.Replace(":", "__", StringComparison.Ordinal);
}

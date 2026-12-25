using Dewiride.Erp.BuildingBlocks.Encryption.Keys;

namespace Dewiride.Erp.BuildingBlocks.Encryption.Fields;

public sealed class FieldProtectionOptions : IEncryptionKeySettings
{
    public const string SectionName = "Erp:Platform:FieldProtection";

    static EncryptionKeySource IEncryptionKeySettings.Source { get; } = new(SectionName, "field protection");

    public string? EncryptionKey { get; set; }

    public string? RetiredEncryptionKeys { get; set; }
}

namespace Dewiride.Erp.BuildingBlocks.Encryption.Keys;

internal interface IEncryptionKeySettings
{
    static abstract EncryptionKeySource Source { get; }

    string? EncryptionKey { get; }

    string? RetiredEncryptionKeys { get; }
}

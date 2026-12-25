using Dewiride.Erp.BuildingBlocks.Encryption.Keys;

namespace Dewiride.Erp.BuildingBlocks.Encryption.Fields;

// Layout (ADR-0072): version | key id length n | key id (n ASCII bytes) | nonce (12) | tag (16) | ciphertext. The value is
// encrypted with AES-256-GCM with every byte before the nonce, followed by the purpose, as associated data.
public static class FieldProtectionFormat
{
    public const byte Version = 1;

    public const int MaxOverhead = LeadSize + EncryptionKey.MaxIdLength + NonceSize + TagSize;

    internal const int LeadSize = 2;

    internal const int NonceSize = 12;

    internal const int TagSize = 16;
}

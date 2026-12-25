using System.Security.Cryptography;
using System.Text;
using Dewiride.Erp.BuildingBlocks.Encryption.Keys;

namespace Dewiride.Erp.BuildingBlocks.Encryption.Fields;

// Messages name the purpose and the key id, never a value or key material.
internal sealed class FieldProtector(KeyRing<FieldProtectionOptions> keys) : IFieldProtector
{
    private const int NonceSize = FieldProtectionFormat.NonceSize;

    private const int TagSize = FieldProtectionFormat.TagSize;

    public byte[] Protect(ReadOnlySpan<byte> value, string purpose)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(purpose);

        var key = keys.Current;
        var headerSize = FieldProtectionFormat.LeadSize + key.Id.Length;
        var result = new byte[headerSize + NonceSize + TagSize + value.Length];
        var span = result.AsSpan();
        span[0] = FieldProtectionFormat.Version;
        span[1] = (byte)key.Id.Length;
        Encoding.ASCII.GetBytes(key.Id, span[FieldProtectionFormat.LeadSize..]);
        var nonce = span.Slice(headerSize, NonceSize);
        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(key.Material, TagSize);
        aes.Encrypt(nonce, value, span[(headerSize + NonceSize + TagSize)..], span.Slice(headerSize + NonceSize, TagSize), AssociatedData(span[..headerSize], purpose));

        return result;
    }

    public byte[] Unprotect(ReadOnlySpan<byte> protectedValue, string purpose)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(purpose);

        if (protectedValue.Length < FieldProtectionFormat.LeadSize || protectedValue[0] != FieldProtectionFormat.Version)
        {
            throw new FieldProtectionException($"A stored value of '{purpose}' is not a protected value of format version {FieldProtectionFormat.Version}.");
        }

        var headerSize = FieldProtectionFormat.LeadSize + protectedValue[1];
        if (protectedValue.Length < headerSize + NonceSize + TagSize)
        {
            throw new FieldProtectionException($"A stored value of '{purpose}' is shorter than a protected value.");
        }

        var keyId = Encoding.ASCII.GetString(protectedValue[FieldProtectionFormat.LeadSize..headerSize]);
        if (!EncryptionKey.IsValidId(keyId))
        {
            throw new FieldProtectionException($"A stored value of '{purpose}' carries a malformed key id.");
        }

        var key = keys.Find(keyId) ?? throw new FieldProtectionException($"A stored value of '{purpose}' was protected with key '{keyId}', which is neither the current nor a retired field protection key.");
        var value = new byte[protectedValue.Length - headerSize - NonceSize - TagSize];
        try
        {
            using var aes = new AesGcm(key.Material, TagSize);
            aes.Decrypt(protectedValue.Slice(headerSize, NonceSize), protectedValue[(headerSize + NonceSize + TagSize)..], protectedValue.Slice(headerSize + NonceSize, TagSize), value, AssociatedData(protectedValue[..headerSize], purpose));
        }
        catch (AuthenticationTagMismatchException exception)
        {
            throw new FieldProtectionException($"A stored value of '{purpose}' does not open under key '{keyId}': it was changed, or it was protected for another purpose or with another key of that id.", exception);
        }

        return value;
    }

    private static byte[] AssociatedData(ReadOnlySpan<byte> header, string purpose) => [.. header, .. Encoding.UTF8.GetBytes(purpose)];
}

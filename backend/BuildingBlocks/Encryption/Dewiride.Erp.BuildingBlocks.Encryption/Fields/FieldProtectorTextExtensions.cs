using System.Security.Cryptography;
using System.Text;

namespace Dewiride.Erp.BuildingBlocks.Encryption.Fields;

public static class FieldProtectorTextExtensions
{
    // The most bytes UTF-8 needs for one UTF-16 code unit.
    private const int MaxBytesPerCharacter = 3;

    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    public static byte[] ProtectText(this IFieldProtector protector, string text, string purpose)
    {
        ArgumentNullException.ThrowIfNull(protector);
        ArgumentNullException.ThrowIfNull(text);

        var bytes = StrictUtf8.GetBytes(text);
        try
        {
            return protector.Protect(bytes, purpose);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }

    public static string UnprotectText(this IFieldProtector protector, byte[] protectedText, string purpose)
    {
        ArgumentNullException.ThrowIfNull(protector);
        ArgumentNullException.ThrowIfNull(protectedText);

        var bytes = protector.Unprotect(protectedText, purpose);
        try
        {
            return StrictUtf8.GetString(bytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }

    public static int MaxProtectedLength(int maxCharacters)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxCharacters);

        return checked((maxCharacters * MaxBytesPerCharacter) + FieldProtectionFormat.MaxOverhead);
    }
}

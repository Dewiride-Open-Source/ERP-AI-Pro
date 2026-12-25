namespace Dewiride.Erp.BuildingBlocks.Encryption.Fields;

// A purpose names the column a value belongs to, and a value opens only for the purpose it was protected for.
public interface IFieldProtector
{
    byte[] Protect(ReadOnlySpan<byte> value, string purpose);

    byte[] Unprotect(ReadOnlySpan<byte> protectedValue, string purpose);
}

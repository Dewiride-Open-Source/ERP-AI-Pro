using System.Text;
using Dewiride.Erp.BuildingBlocks.Encryption.Fields;
using Dewiride.Erp.BuildingBlocks.UnitTests.Encryption.Keys;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Encryption.Fields;

public sealed class FieldProtectorTests
{
    private const string Purpose = "test.samples.payees.pan";

    private const string OtherPurpose = "test.samples.payees.account-number";

    [Theory]
    [InlineData("ABCPE1234F")]
    [InlineData("")]
    [InlineData("\u0930\u093E\u092E \u20B9 \U0001F600")]
    public void UnprotectText_ProtectedForTheSamePurpose_ReturnsTheText(string text)
    {
        var protector = TestProtectors.Create();

        Assert.Equal(text, protector.UnprotectText(protector.ProtectText(text, Purpose), Purpose));
    }

    [Fact]
    public void Protect_SameValueTwice_StoresDifferentBytesThatNeverHoldTheValue()
    {
        var protector = TestProtectors.Create();

        var first = protector.ProtectText("ABCPE1234F", Purpose);
        var second = protector.ProtectText("ABCPE1234F", Purpose);

        Assert.NotEqual(first, second);
        Assert.Equal(-1, first.AsSpan().IndexOf("ABCPE1234F"u8));
        Assert.Equal(-1, second.AsSpan().IndexOf("ABCPE1234F"u8));
    }

    [Theory]
    [InlineData("a")]
    [InlineData("ABCDEFGHIJKLMNOPQRSTUVWXYZ012345")]
    public void ProtectText_LongestText_FitsTheMaximumLength(string keyId)
    {
        var protector = TestProtectors.Create(TestKeys.Create(keyId));

        var stored = protector.ProtectText(new string('\u20B9', 10), Purpose);

        Assert.InRange(stored.Length, 1, FieldProtectorTextExtensions.MaxProtectedLength(10));
        Assert.Equal(FieldProtectionFormat.MaxOverhead - UnusedKeyIdRoom(keyId) + 30, stored.Length);
    }

    [Fact]
    public void Unprotect_ForAnotherPurpose_ThrowsNamingThePurposeAndTheKeyId()
    {
        var key = TestKeys.Create();
        var protector = TestProtectors.Create(key);
        var stored = protector.ProtectText("ABCPE1234F", Purpose);

        var exception = Assert.Throws<FieldProtectionException>(() => protector.Unprotect(stored, OtherPurpose));

        Assert.Contains(OtherPurpose, exception.Message, StringComparison.Ordinal);
        Assert.Contains(key.Id, exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("ABCPE1234F", exception.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Unprotect_AfterARotation_OpensWhatTheRetiredKeyProtected()
    {
        var original = TestKeys.Create();
        var rotated = TestKeys.Create();
        var stored = TestProtectors.Create(original).ProtectText("ABCPE1234F", Purpose);

        var protector = TestProtectors.Create(rotated, original);

        Assert.Equal("ABCPE1234F", protector.UnprotectText(stored, Purpose));
        Assert.Equal(rotated.Id, KeyIdOf(protector.ProtectText("ABCPE1234F", Purpose)));
    }

    [Fact]
    public void Unprotect_KeyRemovedFromTheSettings_ThrowsNamingTheKeyId()
    {
        var original = TestKeys.Create();
        var stored = TestProtectors.Create(original).ProtectText("ABCPE1234F", Purpose);

        var exception = Assert.Throws<FieldProtectionException>(() => TestProtectors.Create().Unprotect(stored, Purpose));

        Assert.Contains(original.Id, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Unprotect_AnyByteChanged_Throws()
    {
        var protector = TestProtectors.Create();
        var stored = protector.ProtectText("ABCPE1234F", Purpose);

        for (var index = 0; index < stored.Length; index++)
        {
            var changed = (byte[])stored.Clone();
            changed[index] ^= 0x01;

            Assert.Throws<FieldProtectionException>(() => protector.Unprotect(changed, Purpose));
        }
    }

    [Fact]
    public void Unprotect_CutShort_Throws()
    {
        var protector = TestProtectors.Create();
        var stored = protector.ProtectText("ABCPE1234F", Purpose);

        for (var length = 0; length < stored.Length; length++)
        {
            Assert.Throws<FieldProtectionException>(() => protector.Unprotect(stored.AsSpan(0, length), Purpose));
        }
    }

    [Fact]
    public void Protect_WithoutAKey_ThrowsNamingTheSetting()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => TestProtectors.WithoutKey().ProtectText("ABCPE1234F", Purpose));

        Assert.StartsWith("Erp:Platform:FieldProtection:EncryptionKey is required", exception.Message, StringComparison.Ordinal);
        Assert.Contains("Erp--Platform--FieldProtection--EncryptionKey", exception.Message, StringComparison.Ordinal);
    }

    private static int UnusedKeyIdRoom(string keyId) => 32 - keyId.Length;

    private static string KeyIdOf(byte[] stored) => Encoding.ASCII.GetString(stored, 2, stored[1]);
}

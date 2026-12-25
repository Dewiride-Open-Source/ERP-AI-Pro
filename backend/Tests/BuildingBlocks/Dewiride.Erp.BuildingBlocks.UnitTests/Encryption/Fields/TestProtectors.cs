using Dewiride.Erp.BuildingBlocks.Encryption.Fields;
using Dewiride.Erp.BuildingBlocks.Encryption.Keys;
using Dewiride.Erp.BuildingBlocks.UnitTests.Encryption.Fakes;
using Dewiride.Erp.BuildingBlocks.UnitTests.Encryption.Keys;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Encryption.Fields;

internal static class TestProtectors
{
    public static IFieldProtector Create() => Create(TestKeys.Create());

    public static IFieldProtector Create(EncryptionKey current, params EncryptionKey[] retired) => new FieldProtector(new KeyRing<FieldProtectionOptions>(
        new SettableOptionsMonitor<FieldProtectionOptions>(new FieldProtectionOptions { EncryptionKey = TestKeys.Setting(current), RetiredEncryptionKeys = TestKeys.RetiredSetting(retired) })));

    public static IFieldProtector WithoutKey() => new FieldProtector(new KeyRing<FieldProtectionOptions>(new SettableOptionsMonitor<FieldProtectionOptions>(new FieldProtectionOptions())));
}

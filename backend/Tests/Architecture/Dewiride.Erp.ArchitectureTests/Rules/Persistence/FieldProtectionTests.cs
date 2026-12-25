using Dewiride.Erp.ArchitectureRules.Rules.Persistence;
using Dewiride.Erp.ArchitectureTests.Rules.Probes.Persistence;

namespace Dewiride.Erp.ArchitectureTests.Rules.Persistence;

public sealed class FieldProtectionTests(CommunityScope scope) : FieldProtectionRules(scope), IClassFixture<CommunityScope>
{
    [Fact]
    public void SharedPurposes_TwoPropertiesUnderOnePurpose_AreReported()
    {
        using var context = new ProbeContexts.Protecting();

        var shared = Assert.Single(SharedPurposes(PropertiesOf(context)));

        Assert.StartsWith($"{ProbeContexts.Protecting.SharedPurpose} protects ", shared, StringComparison.Ordinal);
        Assert.Contains(nameof(ProbeContexts.ProbePayee.Pan), shared, StringComparison.Ordinal);
        Assert.Contains(nameof(ProbeContexts.ProbePayee.BankAccountNumber), shared, StringComparison.Ordinal);
    }

    [Fact]
    public void PurposesOutside_APurposeOutsideTheModulesPermissionPrefix_IsReported()
    {
        using var context = new ProbeContexts.Protecting();

        var outside = Assert.Single(PurposesOutside(PropertiesOf(context), typeof(ProbeContexts).Assembly, "probe.payees."));

        Assert.EndsWith($".{nameof(ProbeContexts.ProbePayee.Reference)} is protected as {ProbeContexts.Protecting.StrayPurpose}, outside probe.payees.", outside, StringComparison.Ordinal);
    }

    [Fact]
    public void ReadableIdentityNumbers_OnlyTheNumbersStoredAsText_AreReported()
    {
        using var context = new ProbeContexts.Protecting();

        var readable = Assert.Single(ReadableIdentityNumbers(PropertiesOf(context)));

        Assert.Contains($".{nameof(ProbeContexts.ProbePayee.AadhaarNumber)} would be readable", readable, StringComparison.Ordinal);
    }
}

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
    public void ReadableIdentityNumbers_OnlyTheNumbersStoredReadably_AreReported()
    {
        using var context = new ProbeContexts.Protecting();

        var readable = ReadableIdentityNumbers(PropertiesOf(context));

        string[] names =
        [
            nameof(ProbeContexts.ProbePayee.AadhaarNumber),
            nameof(ProbeContexts.ProbePayee.AadharNumber),
            nameof(ProbeContexts.ProbePayee.EmployeePan),
            nameof(ProbeContexts.ProbePayee.PANNumber),
            nameof(ProbeContexts.ProbePayee.PayoutAccountNumber),
            nameof(ProbeContexts.ProbePayee.SalaryAccountNumber),
        ];
        Assert.Equal(
            names.Select(name => $"{typeof(ProbeContexts.ProbePayee).FullName}.{name} would be readable in the database; keep it as text protected with IsProtected"),
            readable.Order(StringComparer.Ordinal));
    }
}

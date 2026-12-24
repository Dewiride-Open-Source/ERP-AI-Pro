using Dewiride.Erp.BuildingBlocks.Email.Domain;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Email.Domain;

public sealed class EmailKindsTests
{
    [Theory]
    [InlineData("platform.approvals.decision-waiting")]
    [InlineData("finance.sales.invoice-issued")]
    [InlineData("a.b.c")]
    [InlineData("hr.leave2.request-3-days")]
    public void IsWellFormed_ThreeKebabSegments_Accepts(string kind)
    {
        Assert.True(EmailKinds.IsWellFormed(kind));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("platform")]
    [InlineData("platform.approvals")]
    [InlineData("platform.approvals.decisions.waiting")]
    [InlineData("Platform.approvals.decision")]
    [InlineData("platform.approvals.decision_waiting")]
    [InlineData("platform..decision")]
    [InlineData("platform.approvals.-decision")]
    [InlineData("platform.approvals.decision-")]
    [InlineData("platform.approvals.2decision")]
    [InlineData("platform.approvals.decision\n")]
    public void IsWellFormed_AnythingElse_Refuses(string? kind)
    {
        Assert.False(EmailKinds.IsWellFormed(kind));
    }

    [Fact]
    public void IsWellFormed_LongestKind_IsAcceptedAndOneCharacterMoreIsNot()
    {
        const string prefix = "platform.approvals.";

        Assert.True(EmailKinds.IsWellFormed(prefix + new string('a', EmailKinds.MaxLength - prefix.Length)));
        Assert.False(EmailKinds.IsWellFormed(prefix + new string('a', EmailKinds.MaxLength + 1 - prefix.Length)));
    }
}

using Dewiride.Erp.Modules.Clients.Core.Contracts.Engagements;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Application;

namespace Dewiride.Erp.Modules.Clients.Core.UnitTests.Engagements.Application;

public sealed class EngagementStatesTests
{
    private static readonly DateOnly Today = new(2027, 3, 31);

    [Theory]
    [InlineData(1, null, EngagementState.NotStarted)]
    [InlineData(1, 1, EngagementState.NotStarted)]
    [InlineData(0, null, EngagementState.Running)]
    [InlineData(-400, null, EngagementState.Running)]
    [InlineData(0, 0, EngagementState.Running)]
    [InlineData(-30, 0, EngagementState.Running)]
    [InlineData(-30, -1, EngagementState.Ended)]
    public void Of_FirstAndLastDay_BothCountAsDaysOfTheContract(int startsIn, int? endsIn, EngagementState expected)
    {
        DateOnly? endsOn = endsIn is { } days ? Today.AddDays(days) : null;

        Assert.Equal(expected, EngagementStates.Of(Today.AddDays(startsIn), endsOn, Today));
    }
}

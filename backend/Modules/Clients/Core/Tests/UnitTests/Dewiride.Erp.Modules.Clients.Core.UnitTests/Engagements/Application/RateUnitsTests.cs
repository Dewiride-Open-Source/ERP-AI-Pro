using Dewiride.Erp.Modules.Clients.Core.Contracts.Engagements;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Application;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Rates;

namespace Dewiride.Erp.Modules.Clients.Core.UnitTests.Engagements.Application;

public sealed class RateUnitsTests
{
    [Fact]
    public void ToUnit_EveryUnit_IsTheUnitOfItsNameAndComesBackAsItself()
    {
        Assert.Equal(Enum.GetNames<EngagementRateUnit>(), Enum.GetNames<RateUnit>());
        foreach (var unit in Enum.GetValues<EngagementRateUnit>())
        {
            var kept = RateUnits.ToUnit(unit);

            Assert.Equal(unit.ToString(), kept.ToString());
            Assert.Equal(unit, RateUnits.ToRateUnit(kept));
        }
    }

    [Fact]
    public void ToUnitAndToRateUnit_ValueNobodyDeclares_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RateUnits.ToUnit(default));
        Assert.Throws<ArgumentOutOfRangeException>(() => RateUnits.ToRateUnit(default));
    }
}

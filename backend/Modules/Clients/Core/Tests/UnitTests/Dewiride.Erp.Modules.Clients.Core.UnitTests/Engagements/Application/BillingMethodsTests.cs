using Dewiride.Erp.Modules.Clients.Core.Contracts.Engagements;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Application;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain;

namespace Dewiride.Erp.Modules.Clients.Core.UnitTests.Engagements.Application;

public sealed class BillingMethodsTests
{
    [Fact]
    public void ToMethod_EveryWayOfBilling_IsTheMethodOfItsNameAndComesBackAsItself()
    {
        Assert.Equal(Enum.GetNames<EngagementBilling>(), Enum.GetNames<BillingMethod>());
        foreach (var billing in Enum.GetValues<EngagementBilling>())
        {
            var method = BillingMethods.ToMethod(billing);

            Assert.Equal(billing.ToString(), method.ToString());
            Assert.Equal(billing, BillingMethods.ToBilling(method));
        }
    }

    [Fact]
    public void ToMethodAndToBilling_ValueNobodyDeclares_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => BillingMethods.ToMethod(default));
        Assert.Throws<ArgumentOutOfRangeException>(() => BillingMethods.ToBilling(default));
    }
}

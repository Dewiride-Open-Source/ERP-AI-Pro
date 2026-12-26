using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Taxes.Domain;

namespace Dewiride.Erp.Modules.Clients.Core.UnitTests.Taxes.Domain;

// The company is in Maharashtra (27), which charges State tax, or in Chandigarh (04), which charges Union territory tax.
public sealed class ServiceSupplyTests
{
    private const string Maharashtra = "27";

    private const string Chandigarh = "04";

    private const string Rajasthan = "08";

    [Theory]
    [InlineData(nameof(RecipientKind.Registered), Maharashtra, Maharashtra, true, nameof(GstCharge.CentralAndStateTax))]
    [InlineData(nameof(RecipientKind.Registered), Maharashtra, Maharashtra, false, nameof(GstCharge.CentralAndStateTax))]
    [InlineData(nameof(RecipientKind.Registered), Rajasthan, Maharashtra, true, nameof(GstCharge.IntegratedTax))]
    [InlineData(nameof(RecipientKind.Registered), Rajasthan, Maharashtra, false, nameof(GstCharge.IntegratedTax))]
    [InlineData(nameof(RecipientKind.Registered), Chandigarh, Chandigarh, true, nameof(GstCharge.CentralAndUnionTerritoryTax))]
    [InlineData(nameof(RecipientKind.Registered), Chandigarh, Chandigarh, false, nameof(GstCharge.CentralAndUnionTerritoryTax))]
    [InlineData(nameof(RecipientKind.Registered), Chandigarh, Maharashtra, true, nameof(GstCharge.IntegratedTax))]
    [InlineData(nameof(RecipientKind.Registered), Maharashtra, Chandigarh, false, nameof(GstCharge.IntegratedTax))]
    [InlineData(nameof(RecipientKind.Unregistered), Maharashtra, Maharashtra, true, nameof(GstCharge.CentralAndStateTax))]
    [InlineData(nameof(RecipientKind.Unregistered), Maharashtra, Maharashtra, false, nameof(GstCharge.CentralAndStateTax))]
    [InlineData(nameof(RecipientKind.Unregistered), Rajasthan, Maharashtra, true, nameof(GstCharge.IntegratedTax))]
    [InlineData(nameof(RecipientKind.Unregistered), Rajasthan, Maharashtra, false, nameof(GstCharge.IntegratedTax))]
    [InlineData(nameof(RecipientKind.Unregistered), Chandigarh, Chandigarh, true, nameof(GstCharge.CentralAndUnionTerritoryTax))]
    [InlineData(nameof(RecipientKind.Unregistered), Chandigarh, Chandigarh, false, nameof(GstCharge.CentralAndUnionTerritoryTax))]
    [InlineData(nameof(RecipientKind.SpecialEconomicZone), Maharashtra, Maharashtra, true, nameof(GstCharge.ZeroRated))]
    [InlineData(nameof(RecipientKind.SpecialEconomicZone), Maharashtra, Maharashtra, false, nameof(GstCharge.IntegratedTax))]
    [InlineData(nameof(RecipientKind.SpecialEconomicZone), Rajasthan, Maharashtra, true, nameof(GstCharge.ZeroRated))]
    [InlineData(nameof(RecipientKind.SpecialEconomicZone), Rajasthan, Maharashtra, false, nameof(GstCharge.IntegratedTax))]
    [InlineData(nameof(RecipientKind.SpecialEconomicZone), Chandigarh, Chandigarh, true, nameof(GstCharge.ZeroRated))]
    [InlineData(nameof(RecipientKind.SpecialEconomicZone), Chandigarh, Chandigarh, false, nameof(GstCharge.IntegratedTax))]
    [InlineData(nameof(RecipientKind.Overseas), null, Maharashtra, true, nameof(GstCharge.ZeroRated))]
    [InlineData(nameof(RecipientKind.Overseas), null, Maharashtra, false, nameof(GstCharge.IntegratedTax))]
    [InlineData(nameof(RecipientKind.Overseas), null, Chandigarh, true, nameof(GstCharge.ZeroRated))]
    [InlineData(nameof(RecipientKind.Overseas), null, Chandigarh, false, nameof(GstCharge.IntegratedTax))]
    public void ChargeOn_KindAndStateOfTheClient_IsTheChargeTheActsName(string recipient, string? recipientState, string companyState, bool hasLetter, string expected)
    {
        var supplier = new Supplier(companyState, UnionTerritoryTax: companyState == Chandigarh, HasLetterOfUndertaking: hasLetter);

        Assert.Equal(Enum.Parse<GstCharge>(expected), ServiceSupply.ChargeOn(Enum.Parse<RecipientKind>(recipient), recipientState, supplier));
    }
}

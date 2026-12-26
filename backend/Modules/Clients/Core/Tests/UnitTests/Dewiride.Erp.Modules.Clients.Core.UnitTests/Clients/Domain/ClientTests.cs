using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;

namespace Dewiride.Erp.Modules.Clients.Core.UnitTests.Clients.Domain;

public sealed class ClientTests
{
    [Fact]
    public void Create_Profile_IsAnActiveClientWithItsDetailsUnderAVersion7Id()
    {
        var profile = ClientProfile.From(ClientEntries.Registered).Value;

        var client = Client.Create(profile);

        Assert.Equal(7, client.Id.Value.Version);
        Assert.Equal(ActivityStatus.Active, client.Status);
        AssertDescribes(profile, client);
    }

    [Fact]
    public void Describe_ProfileOfAnotherKind_LeavesNothingOfTheKindBefore()
    {
        var client = Client.Create(ClientProfile.From(ClientEntries.Registered).Value);
        client.MakeInactive();
        var abroad = ClientProfile.From(ClientEntries.Overseas).Value;

        client.Describe(abroad);

        AssertDescribes(abroad, client);
        Assert.Null(client.Gstin);
        Assert.Null(client.StateCode);
        Assert.Null(client.Tan);
        Assert.Equal(ActivityStatus.Inactive, client.Status);
    }

    [Fact]
    public void MakeInactive_ThenActive_EndsActive()
    {
        var client = Client.Create(ClientProfile.From(ClientEntries.Unregistered).Value);

        client.MakeInactive();
        Assert.Equal(ActivityStatus.Inactive, client.Status);

        client.MakeActive();
        Assert.Equal(ActivityStatus.Active, client.Status);
    }

    [Theory]
    [InlineData(nameof(WithheldTax.TechnicalServices))]
    [InlineData(nameof(WithheldTax.ProfessionalServices))]
    [InlineData(nameof(WithheldTax.ContractWork))]
    [InlineData(nameof(WithheldTax.Nothing))]
    public void Withhold_ByAClientInIndia_KeepsWhatIsWithheldThroughAChangeOfItsDetails(string withheld)
    {
        var tax = Enum.Parse<WithheldTax>(withheld);
        var client = Client.Create(ClientProfile.From(ClientEntries.Registered).Value);

        Assert.Null(client.TaxDeduction);
        Assert.True(client.Withhold(tax).IsSuccess);
        client.Describe(ClientProfile.From(ClientEntries.Unregistered).Value);

        Assert.Equal(tax, client.TaxDeduction);
    }

    [Fact]
    public void Withhold_ByAClientOutsideIndia_FailsAndKeepsNothing()
    {
        var client = Client.Create(ClientProfile.From(ClientEntries.Overseas).Value);

        var result = client.Withhold(WithheldTax.TechnicalServices);

        Assert.Equal(ClientErrors.TaxDeductionNotOfKind, result.Error);
        Assert.Null(client.TaxDeduction);
    }

    [Fact]
    public void Describe_ClientThatMovedOutsideIndia_ForgetsWhatWasWithheld()
    {
        var client = Client.Create(ClientProfile.From(ClientEntries.Registered).Value);
        client.Withhold(WithheldTax.ContractWork);

        client.Describe(ClientProfile.From(ClientEntries.Overseas).Value);

        Assert.Null(client.TaxDeduction);
    }

    private static void AssertDescribes(ClientProfile profile, Client client)
    {
        foreach (var expected in typeof(ClientProfile).GetProperties())
        {
            var actual = typeof(Client).GetProperty(expected.Name);
            Assert.NotNull(actual);
            Assert.Equal(expected.GetValue(profile), actual.GetValue(client));
        }
    }
}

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

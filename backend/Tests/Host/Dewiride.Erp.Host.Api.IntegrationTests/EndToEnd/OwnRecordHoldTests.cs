using System.Net;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;
using Dewiride.Erp.Testing.EndToEnd;
using Dewiride.Erp.Testing.EndToEnd.OwnRecord;

namespace Dewiride.Erp.Host.Api.IntegrationTests.EndToEnd;

public sealed class OwnRecordHoldTests(OwnRecordHoldTests.Fixture fixture) : IClassFixture<OwnRecordHoldTests.Fixture>
{
    private static readonly Uri Hold = new(OwnRecordHold.Path, UriKind.Relative);

    private static readonly Uri OwnRecord = new("/api/identity/users/me", UriKind.Relative);

    // One after another, they take longer than the one read that would answer if it were not held.
    private const int ReadsOfAnotherPerson = 10;

    [Fact]
    public async Task Put_ByAPersonWithoutARequestToken_HoldsTheirOwnRecordBackUntilTheDelete()
    {
        using var client = TestSignIn.CreateClientWithoutRequestToken(fixture.Factory);
        await SignInAsync(client);
        using var other = TestSignIn.CreateClient(fixture.Factory);
        await SignInAsync(other);

        using var held = await client.PutAsync(Hold, content: null, TestContext.Current.CancellationToken);
        var own = client.GetAsync(OwnRecord, TestContext.Current.CancellationToken);
        List<HttpStatusCode> others = [];
        while (others.Count < ReadsOfAnotherPerson)
        {
            using var othersAnswer = await other.GetAsync(OwnRecord, TestContext.Current.CancellationToken);
            others.Add(othersAnswer.StatusCode);
        }

        var answeredWhileHeld = own.IsCompleted;
        using var letGo = await client.DeleteAsync(Hold, TestContext.Current.CancellationToken);
        using var answer = await own;

        Assert.Equal(HttpStatusCode.NoContent, held.StatusCode);
        Assert.All(others, status => Assert.Equal(HttpStatusCode.OK, status));
        Assert.False(answeredWhileHeld);
        Assert.Equal(HttpStatusCode.NoContent, letGo.StatusCode);
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
    }

    [Fact]
    public async Task Put_HeldTwiceAndLetGoOnce_AnswersAgain()
    {
        using var client = TestSignIn.CreateClient(fixture.Factory);
        await SignInAsync(client);

        using var held = await client.PutAsync(Hold, content: null, TestContext.Current.CancellationToken);
        using var heldAgain = await client.PutAsync(Hold, content: null, TestContext.Current.CancellationToken);
        using var letGo = await client.DeleteAsync(Hold, TestContext.Current.CancellationToken);
        using var answer = await client.GetAsync(OwnRecord, TestContext.Current.CancellationToken);
        using var letGoAgain = await client.DeleteAsync(Hold, TestContext.Current.CancellationToken);

        Assert.All([held, heldAgain, letGo, letGoAgain], response => Assert.Equal(HttpStatusCode.NoContent, response.StatusCode));
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
    }

    [Fact]
    public async Task PutAndDelete_WithoutASession_Answer401()
    {
        using var anonymous = fixture.Factory.CreateClient();

        using var held = await anonymous.PutAsync(Hold, content: null, TestContext.Current.CancellationToken);
        using var letGo = await anonymous.DeleteAsync(Hold, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, held.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, letGo.StatusCode);
    }

    [Fact]
    public async Task Map_InTheDevelopmentEnvironment_StopsTheHostFromStarting()
    {
        await using var factory = new ErpApiFactory().WithTestServices(OwnRecordHold.Register).WithTestEndpoints(OwnRecordHold.Map);

        var exception = Assert.IsType<InvalidOperationException>(factory.StartFailure());

        Assert.Contains(EndToEndHost.EnvironmentName, exception.Message, StringComparison.Ordinal);
    }

    private static async Task SignInAsync(HttpClient client)
    {
        using var response = await client.PostAsync(new Uri($"{PersonaSignIn.PathPrefix}/accountant", UriKind.Relative), content: null, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    public sealed class Fixture : IAsyncDisposable
    {
        public ErpApiFactory Factory { get; } = ErpApiFactory.ForEnvironment(EndToEndHost.EnvironmentName)
            .WithTestServices(OwnRecordHold.Register)
            .WithTestEndpoints(PersonaSignIn.Map)
            .WithTestEndpoints(OwnRecordHold.Map);

        public ValueTask DisposeAsync() => Factory.DisposeAsync();
    }
}

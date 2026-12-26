using System.Net;
using Dewiride.Erp.BuildingBlocks.Application.Actors;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;
using Dewiride.Erp.Testing.Finance;

namespace Dewiride.Erp.Modules.Finance.Core.IntegrationTests.Shared;

// A person who holds a role signs in through the real session cookie: the roles an administrator gives a record count only for
// a session, because a request signed in by the test header runs no admission. The record is registered with its roles first,
// and the first sign-in finds it by the work email.
public sealed class FinanceHost : IAsyncDisposable
{
    private const string PeopleRoute = "/api/identity/users";

    public ErpApiFactory Factory { get; } = new ErpApiFactory().WithTestEndpoints(TestSignIn.Map);

    public HttpClient Administrator() => Factory.CreateClient().AsUser(TestUsers.Administrator);

    public async Task<HttpClient> SignInAsync(params string[] roles)
    {
        var objectId = Guid.CreateVersion7();

        return await SignInAsync(new TestUser(objectId, "Meera Joshi", $"person.{objectId:N}@dewiride.test", [AppRoles.User]), roles);
    }

    public async Task<HttpClient> SignInAsync(TestUser user, params string[] roles)
    {
        ArgumentNullException.ThrowIfNull(user);

        await RegisterAsync(user, roles);
        Factory.Services.GetRequiredService<TestTokenEndpoint>().Admit(user);
        var client = TestSignIn.CreateClient(Factory);
        using var signIn = await TestSignIn.SignInAsync(client, user);

        return client;
    }

    public Task ClearRegistrationAsync() => CompanyGstResets.ResetAsync(Factory.Services, TestContext.Current.CancellationToken);

    public ValueTask DisposeAsync() => Factory.DisposeAsync();

    private async Task RegisterAsync(TestUser user, string[] roles)
    {
        using var administrator = Administrator();
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(PeopleRoute, UriKind.Relative))
        {
            Content = JsonContent.Create(new { displayName = user.Name, workEmail = user.UserName, roles }),
        };
        request.Headers.Add("Idempotency-Key", Guid.CreateVersion7().ToString());
        using var response = await administrator.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}

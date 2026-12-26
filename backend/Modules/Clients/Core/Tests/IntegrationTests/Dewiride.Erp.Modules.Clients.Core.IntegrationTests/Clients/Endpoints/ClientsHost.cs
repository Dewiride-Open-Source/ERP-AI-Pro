using Dewiride.Erp.BuildingBlocks.Application.Actors;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Shared;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;

// A person who holds a role signs in through the real session cookie: the roles an administrator gives a record count only for
// a session, because a request signed in by the test header runs no admission. The record is registered with its roles first,
// and the first sign-in finds it by the work email.
public sealed class ClientsHost : IAsyncDisposable
{
    public ErpApiFactory Factory { get; } = new ErpApiFactory().WithTestEndpoints(TestSignIn.Map);

    public HttpClient Administrator() => Factory.CreateClient().AsUser(TestUsers.Administrator);

    public async Task<HttpClient> SignInAsync(params string[] roles)
    {
        var user = new TestUser(Guid.CreateVersion7(), "Meera Joshi", CompanyApi.UniqueWorkEmail(), [AppRoles.User]);
        using var administrator = Administrator();
        await CompanyApi.RegisterPersonAsync(administrator, user.Name, user.UserName, roles);

        return await SignInAsync(user);
    }

    public async Task<HttpClient> SignInAsync(TestUser user)
    {
        Factory.Services.GetRequiredService<TestTokenEndpoint>().Admit(user);
        var client = TestSignIn.CreateClient(Factory);
        using var signIn = await TestSignIn.SignInAsync(client, user);

        return client;
    }

    public ValueTask DisposeAsync() => Factory.DisposeAsync();
}

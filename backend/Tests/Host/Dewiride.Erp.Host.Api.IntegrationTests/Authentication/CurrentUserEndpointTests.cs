using System.Net;
using System.Text.Json;
using Dewiride.Erp.BuildingBlocks.Application.Actors;
using Dewiride.Erp.BuildingBlocks.Authentication;
using Dewiride.Erp.BuildingBlocks.Endpoints.Errors;
using Dewiride.Erp.BuildingBlocks.Modules;
using Dewiride.Erp.Modules.Identity.Users.Contracts;
using Dewiride.Erp.Modules.Platform.Approvals.Contracts;
using Dewiride.Erp.Modules.Platform.Attachments.Contracts.Files;
using Dewiride.Erp.Modules.Platform.ReferenceData.Contracts;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;

namespace Dewiride.Erp.Host.Api.IntegrationTests.Authentication;

public sealed class CurrentUserEndpointTests(CurrentUserEndpointTests.Fixture fixture) : IClassFixture<CurrentUserEndpointTests.Fixture>
{
    [Fact]
    public async Task Get_SignedInWithTheSessionCookie_ReturnsTheObjectIdNameUserNameRolesAndPermissionsOfThePerson()
    {
        using var client = TestSignIn.CreateClient(fixture.Factory);
        using var signIn = await TestSignIn.SignInAsync(client, TestUsers.Administrator);

        using var response = await client.GetAsync(new Uri(AuthPaths.Me, UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(["id", "name", "userName", "roles", "permissions"], body.RootElement.EnumerateObject().Select(property => property.Name));
        Assert.Equal(TestUsers.Administrator.ObjectId, body.RootElement.GetProperty("id").GetGuid());
        Assert.Equal(TestUsers.Administrator.Name, body.RootElement.GetProperty("name").GetString());
        Assert.Equal(TestUsers.Administrator.UserName, body.RootElement.GetProperty("userName").GetString());
        Assert.Equal(TestUsers.Administrator.Roles, body.RootElement.GetProperty("roles").EnumerateArray().Select(role => role.GetString()));
        Assert.Equal(fixture.Factory.Services.GetRequiredService<PermissionCatalog>().Names, body.RootElement.GetProperty("permissions").EnumerateArray().Select(permission => permission.GetString()));
    }

    [Fact]
    public async Task Get_SignedInThroughTheTestHeader_ReturnsThatPersonWithTheEmployeePermissions()
    {
        using var client = fixture.Factory.CreateClient().AsUser(TestUsers.Accountant);

        using var response = await client.GetAsync(new Uri(AuthPaths.Me, UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(TestUsers.Accountant.ObjectId, body.RootElement.GetProperty("id").GetGuid());
        Assert.Equal([AppRoles.User], body.RootElement.GetProperty("roles").EnumerateArray().Select(role => role.GetString()));
        Assert.Equal(
            [
                UsersPermissions.ReadDepartments,
                UsersPermissions.ReadDesignations,
                UsersPermissions.ReadOrgChart,
                ApprovalsPermissions.Decide,
                ApprovalsPermissions.Read,
                ApprovalsPermissions.Withdraw,
                AttachmentsPermissions.Read,
                AttachmentsPermissions.Upload,
                AttachmentsPermissions.UseRecordFiles,
                ReferenceDataPermissions.ReadLists,
            ],
            body.RootElement.GetProperty("permissions").EnumerateArray().Select(permission => permission.GetString()));
    }

    [Fact]
    public async Task Get_Anonymously_AnswersUnauthenticatedWithoutALocation()
    {
        using var client = TestSignIn.CreateClient(fixture.Factory);

        using var response = await client.GetAsync(new Uri(AuthPaths.Me, UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Null(response.Headers.Location);
        Assert.False(response.Headers.Contains("WWW-Authenticate"));
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(ProblemTypes.RequestUnauthenticated, body.RootElement.GetProperty("code").GetString());
        Assert.Equal(AuthenticationProblems.UnauthenticatedTitle, body.RootElement.GetProperty("title").GetString());
    }

    public sealed class Fixture : IAsyncDisposable
    {
        public ErpApiFactory Factory { get; } = new ErpApiFactory().WithTestEndpoints(TestSignIn.Map);

        public ValueTask DisposeAsync() => Factory.DisposeAsync();
    }
}

using System.Net;
using Dewiride.Erp.BuildingBlocks.Kernel.Access;
using Dewiride.Erp.BuildingBlocks.Modules;
using Dewiride.Erp.Modules.Platform.Email.Contracts;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;
using Dewiride.Erp.Testing.Authorization;

namespace Dewiride.Erp.Modules.Platform.Email.IntegrationTests.Messages.Endpoints;

public sealed class EmailPermissionTests(ErpApiFactory factory) : IClassFixture<ErpApiFactory>
{
    [Theory]
    [InlineData("GET", "/api/platform/email/delivery", EmailPermissions.Read)]
    [InlineData("GET", "/api/platform/email/messages", EmailPermissions.Read)]
    [InlineData("POST", "/api/platform/email/messages/tests", EmailPermissions.Send)]
    [InlineData("POST", "/api/platform/email/messages/{id:guid}/send-again", EmailPermissions.Send)]
    public void Route_OfEachUseCase_RequiresItsOwnPermission(string method, string route, string permission)
    {
        Assert.Equal(permission, RoutePermissions.Of(factory.Services, method, route));
    }

    [Theory]
    [InlineData(EmailPermissions.Read)]
    [InlineData(EmailPermissions.Send)]
    public void PermissionsOf_EveryRoleButAdministrator_LeaveTheEmailPermissionToTheAdministrator(string permission)
    {
        var catalog = factory.Services.GetRequiredService<PermissionCatalog>();
        var others = Enum.GetValues<ErpRole>().Where(role => role != ErpRole.Administrator).ToList();

        Assert.Contains(permission, catalog.PermissionsOf([ErpRole.Administrator]));
        Assert.NotEmpty(others);
        Assert.DoesNotContain(permission, catalog.PermissionsOf(others));
    }

    [Theory]
    [InlineData("GET", "/delivery")]
    [InlineData("GET", "/messages")]
    [InlineData("POST", "/messages/tests")]
    [InlineData("POST", "/messages/{id}/send-again")]
    public async Task Request_AsAPersonWithoutThePermission_AnswersForbidden(string method, string route)
    {
        using var client = factory.CreateClient().AsUser(TestUsers.Accountant);
        using var request = new HttpRequestMessage(new HttpMethod(method), EmailApi.RouteFor(route));

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        await EmailApi.AssertProblemAsync(response, HttpStatusCode.Forbidden, "request.forbidden");
    }

    [Theory]
    [InlineData("GET", "/delivery")]
    [InlineData("GET", "/messages")]
    [InlineData("POST", "/messages/tests")]
    [InlineData("POST", "/messages/{id}/send-again")]
    public async Task Request_Anonymous_AnswersUnauthenticated(string method, string route)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), EmailApi.RouteFor(route));

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}

using System.Net;
using Dewiride.Erp.Modules.Clients.Core.Contracts;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;
using Dewiride.Erp.Testing.Authorization;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Taxes.Endpoints;

public sealed class TaxAccessTests(ClientsHost host) : IClassFixture<ClientsHost>
{
    [Theory]
    [InlineData("GET", ClientsApi.Route + "/{id:guid}/taxes", CorePermissions.ReadClients)]
    [InlineData("GET", TaxesApi.DeductionsRoute, CorePermissions.ReadClients)]
    [InlineData("PUT", ClientsApi.Route + "/{id:guid}/tax-deduction", CorePermissions.ChangeClients)]
    public void Route_OfEachUseCase_RequiresItsOwnPermission(string method, string route, string permission)
    {
        Assert.Equal(permission, RoutePermissions.Of(host.Factory.Services, method, route));
    }

    [Theory]
    [InlineData]
    [InlineData("hr")]
    public async Task EveryRoute_AsAnEmployeeOrHr_Returns403(params string[] roles)
    {
        using var administrator = host.Administrator();
        var created = await ClientsApi.CreateAsync(administrator, ClientBody.Registered());
        using var person = await host.SignInAsync(roles);

        using var taxes = await TaxesApi.GetAsync(person, created.Id);
        using var deductions = await TaxesApi.GetDeductionsAsync(person);
        using var changed = await ClientsApi.ChangeTaxDeductionAsync(person, created.Id, "nothing", created.Version);

        await ClientsApi.AssertProblemAsync(taxes, HttpStatusCode.Forbidden, "request.forbidden");
        await ClientsApi.AssertProblemAsync(deductions, HttpStatusCode.Forbidden, "request.forbidden");
        await ClientsApi.AssertProblemAsync(changed, HttpStatusCode.Forbidden, "request.forbidden");
    }

    [Fact]
    public async Task Taxes_AsFinanceAndAsAManager_AreChangedByTheOneAndReadByBoth()
    {
        using var finance = await host.SignInAsync("finance");
        using var manager = await host.SignInAsync("manager");
        var created = await ClientsApi.CreateAsync(finance, ClientBody.Registered());

        using var refused = await ClientsApi.ChangeTaxDeductionAsync(manager, created.Id, "nothing", created.Version);
        using var changed = await ClientsApi.ChangeTaxDeductionAsync(finance, created.Id, "contractWork", created.Version);

        await ClientsApi.AssertProblemAsync(refused, HttpStatusCode.Forbidden, "request.forbidden");
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        Assert.Equal(ClientTaxDeduction.ContractWork, (await TaxesApi.ReadAsync(manager, created.Id)).Deduction?.TaxDeduction);
        Assert.Equal(3, (await TaxesApi.ReadDeductionsAsync(manager)).Deductions.Count);
    }
}

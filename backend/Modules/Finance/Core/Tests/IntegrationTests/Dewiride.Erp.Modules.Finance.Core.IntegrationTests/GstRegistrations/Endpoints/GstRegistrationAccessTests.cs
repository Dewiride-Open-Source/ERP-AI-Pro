using System.Net;
using Dewiride.Erp.Modules.Finance.Core.Contracts;
using Dewiride.Erp.Modules.Finance.Core.IntegrationTests.Shared;
using Dewiride.Erp.Testing.Authorization;

namespace Dewiride.Erp.Modules.Finance.Core.IntegrationTests.GstRegistrations.Endpoints;

[Collection(CompanyRegistration.Name)]
public sealed class GstRegistrationAccessTests(FinanceHost host) : IAsyncLifetime
{
    private const string Gstin = "27AAAAA0000A1Z5";

    private const string Year = "2026-27";

    public async ValueTask InitializeAsync() => await host.ClearRegistrationAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Theory]
    [InlineData("GET", "", CorePermissions.ReadGstRegistration)]
    [InlineData("POST", "", CorePermissions.ChangeGstRegistration)]
    [InlineData("PUT", "", CorePermissions.ChangeGstRegistration)]
    [InlineData("POST", "/letters-of-undertaking", CorePermissions.ChangeGstRegistration)]
    [InlineData("PUT", "/letters-of-undertaking/{financialYear}", CorePermissions.ChangeGstRegistration)]
    [InlineData("DELETE", "/letters-of-undertaking/{financialYear}", CorePermissions.ChangeGstRegistration)]
    public void Route_OfEachUseCase_RequiresItsOwnPermission(string method, string suffix, string permission)
    {
        Assert.Equal(permission, RoutePermissions.Of(host.Factory.Services, method, GstRegistrationApi.Route + suffix));
    }

    [Theory]
    [InlineData]
    [InlineData("hr")]
    public async Task EveryRoute_AsAnEmployeeOrHr_Returns403(params string[] roles)
    {
        using var person = await host.SignInAsync(roles);

        using var read = await person.GetAsync(GstRegistrationApi.Path(), TestContext.Current.CancellationToken);

        await GstRegistrationApi.AssertProblemAsync(read, HttpStatusCode.Forbidden, "request.forbidden");
        await AssertMayNotChangeAsync(person);
    }

    [Fact]
    public async Task GstRegistration_AsAManager_IsReadButNeverChanged()
    {
        using var administrator = host.Administrator();
        await GstRegistrationApi.EnteredAsync(administrator, Gstin);
        var entered = await GstRegistrationApi.EnteredLetterAsync(administrator, Year, "AD270326000000A");
        using var manager = await host.SignInAsync("manager");

        var read = await GstRegistrationApi.ReadAsync(manager);

        Assert.Equivalent(entered, read, strict: true);
        await AssertMayNotChangeAsync(manager);
        Assert.Equivalent(entered, await GstRegistrationApi.ReadAsync(administrator), strict: true);
    }

    [Fact]
    public async Task GstRegistration_AsFinance_IsEnteredChangedAndItsLetterDeleted()
    {
        using var finance = await host.SignInAsync("finance");

        var entered = await GstRegistrationApi.EnteredAsync(finance, Gstin);
        var changed = await GstRegistrationApi.ChangedAsync(finance, "08AAAAA0000A1Z5", entered.Version);
        var letter = Assert.Single((await GstRegistrationApi.EnteredLetterAsync(finance, Year, "AD080326000000A")).LettersOfUndertaking);
        var corrected = Assert.Single((await GstRegistrationApi.ChangedLetterAsync(finance, Year, "AD080326000000B", letter.Version)).LettersOfUndertaking);
        using var deleted = await GstRegistrationApi.DeleteLetterAsync(finance, Year);

        Assert.Equal(("27", "08"), (entered.StateCode, changed.StateCode));
        Assert.Equal((Year, "AD080326000000B"), (corrected.FinancialYear, corrected.Number));
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Empty((await GstRegistrationApi.ReadAsync(finance)).LettersOfUndertaking);
    }

    private static async Task AssertMayNotChangeAsync(HttpClient person)
    {
        using var entered = await GstRegistrationApi.EnterAsync(person, Gstin);
        using var changed = await GstRegistrationApi.ChangeAsync(person, Gstin, version: null);
        using var letter = await GstRegistrationApi.EnterLetterAsync(person, Year, "AD270326000000A");
        using var changedLetter = await GstRegistrationApi.ChangeLetterAsync(person, Year, "AD270326000000A", version: null);
        using var deletedLetter = await GstRegistrationApi.DeleteLetterAsync(person, Year);

        await GstRegistrationApi.AssertProblemAsync(entered, HttpStatusCode.Forbidden, "request.forbidden");
        await GstRegistrationApi.AssertProblemAsync(changed, HttpStatusCode.Forbidden, "request.forbidden");
        await GstRegistrationApi.AssertProblemAsync(letter, HttpStatusCode.Forbidden, "request.forbidden");
        await GstRegistrationApi.AssertProblemAsync(changedLetter, HttpStatusCode.Forbidden, "request.forbidden");
        await GstRegistrationApi.AssertProblemAsync(deletedLetter, HttpStatusCode.Forbidden, "request.forbidden");
    }
}

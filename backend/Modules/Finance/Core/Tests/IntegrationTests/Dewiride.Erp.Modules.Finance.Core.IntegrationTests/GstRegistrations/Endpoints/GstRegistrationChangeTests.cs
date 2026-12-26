using System.Net;
using Dewiride.Erp.BuildingBlocks.Application.Actors;
using Dewiride.Erp.BuildingBlocks.Kernel.Time;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Endpoints.Responses;
using Dewiride.Erp.Modules.Finance.Core.IntegrationTests.Shared;
using Dewiride.Erp.Testing.Authentication;

namespace Dewiride.Erp.Modules.Finance.Core.IntegrationTests.GstRegistrations.Endpoints;

[Collection(CompanyRegistration.Name)]
public sealed class GstRegistrationChangeTests(FinanceHost host) : IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await host.ClearRegistrationAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Get_BeforeANumberIsEntered_AnswersTheYearOfTodayAndNothingElse()
    {
        using var client = host.Administrator();

        var read = await GstRegistrationApi.ReadAsync(client);

        Assert.Equal((null, null, null, null), (read.Gstin, read.StateCode, read.StateName, read.Version));
        Assert.Equal(FinancialYear.Current(TimeProvider.System).Label, read.CurrentFinancialYear);
        Assert.Empty(read.LettersOfUndertaking);
    }

    [Fact]
    public async Task Enter_NumberTypedInGroups_KeepsItTidyNamesItsStateAndAnswersItsAddress()
    {
        using var client = host.Administrator();

        using var response = await GstRegistrationApi.EnterAsync(client, " 27-aaaaa 0000a-1z5 ");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(GstRegistrationApi.Path(), response.Headers.Location);
        var entered = await GstRegistrationApi.ReadAsync<GstRegistrationResponse>(response);
        Assert.Equal(("27AAAAA0000A1Z5", "27", "Maharashtra"), (entered.Gstin, entered.StateCode, entered.StateName));
        Assert.NotNull(entered.Version);
        Assert.Equivalent(entered, await GstRegistrationApi.ReadAsync(client), strict: true);
    }

    [Fact]
    public async Task Enter_SameIdempotencyKeyTwice_EntersTheNumberOnceAndReplaysTheAnswer()
    {
        using var client = host.Administrator();
        var key = Guid.CreateVersion7().ToString();

        using var first = await GstRegistrationApi.EnterAsync(client, "27AAAAA0000A1Z5", key);
        using var second = await GstRegistrationApi.EnterAsync(client, "27AAAAA0000A1Z5", key);

        await GstRegistrationApi.AssertReplayedAsync(first, second);
    }

    [Fact]
    public async Task Enter_WithoutAnIdempotencyKey_Returns400AndEntersNothing()
    {
        using var client = host.Administrator();

        using var response = await client.PostAsJsonAsync(GstRegistrationApi.Path(), new { gstin = "27AAAAA0000A1Z5" }, TestContext.Current.CancellationToken);

        await GstRegistrationApi.AssertProblemAsync(response, HttpStatusCode.BadRequest, "idempotency.key-missing");
        Assert.Null((await GstRegistrationApi.ReadAsync(client)).Gstin);
    }

    [Theory]
    [InlineData(null, "request.invalid")]
    [InlineData("  ", "request.invalid")]
    [InlineData("27AAAAA0000A1Z", "gst-registration.gstin-invalid")]
    [InlineData("99AAAAA0000A1Z5", "gst-registration.gstin-state-unknown")]
    [InlineData("25AAAAA0000A1Z5", "gst-registration.gstin-state-unknown")]
    public async Task Enter_NumberThatIsMissingMalformedOrOfNoStateToday_Returns400KeyedByGstinAndEntersNothing(string? gstin, string code)
    {
        using var client = host.Administrator();

        using var response = await GstRegistrationApi.EnterAsync(client, gstin);

        await GstRegistrationApi.AssertInvalidAsync(response, code, "gstin");
        Assert.Null((await GstRegistrationApi.ReadAsync(client)).Gstin);
    }

    [Fact]
    public async Task Enter_FromAPageThatShowedNoNumberYet_Returns409AndKeepsTheOneEntered()
    {
        using var client = host.Administrator();
        await GstRegistrationApi.EnteredAsync(client, "27AAAAA0000A1Z5");

        using var second = await GstRegistrationApi.EnterAsync(client, "08AAAAA0000A1Z5");

        await GstRegistrationApi.AssertProblemAsync(second, HttpStatusCode.Conflict, "concurrency.conflict");
        Assert.Equal("27AAAAA0000A1Z5", (await GstRegistrationApi.ReadAsync(client)).Gstin);
    }

    [Fact]
    public async Task Enter_ByTwoPeopleAtOnce_EntersOneNumberAndRefusesTheOther()
    {
        using var client = host.Administrator();

        var answers = await Task.WhenAll(
            GstRegistrationApi.EnterAsync(client, "27AAAAA0000A1Z5"),
            GstRegistrationApi.EnterAsync(client, "08AAAAA0000A1Z5"));

        try
        {
            Assert.Equal([HttpStatusCode.Created, HttpStatusCode.Conflict], answers.Select(answer => answer.StatusCode).Order());
        }
        finally
        {
            Array.ForEach(answers, answer => answer.Dispose());
        }
    }

    [Fact]
    public async Task Change_ToAnotherNumber_ChangesTheStateAndKeepsTheLetters()
    {
        using var client = host.Administrator();
        await GstRegistrationApi.EnteredAsync(client, "27AAAAA0000A1Z5");
        var entered = await GstRegistrationApi.EnteredLetterAsync(client, "2026-27", "AD270326000000A");

        var changed = await GstRegistrationApi.ChangedAsync(client, "08AAAAA0000A1Z5", entered.Version);

        Assert.Equal(("08AAAAA0000A1Z5", "08", "Rajasthan"), (changed.Gstin, changed.StateCode, changed.StateName));
        Assert.Equal(entered.LettersOfUndertaking, changed.LettersOfUndertaking);
    }

    [Theory]
    [InlineData(null, "request.invalid")]
    [InlineData("08AAAAA0000A1Z", "gst-registration.gstin-invalid")]
    [InlineData("25AAAAA0000A1Z5", "gst-registration.gstin-state-unknown")]
    public async Task Change_ToANumberThatIsMissingMalformedOrOfNoStateToday_Returns400KeyedByGstinAndKeepsTheOneEntered(string? gstin, string code)
    {
        using var client = host.Administrator();
        var entered = await GstRegistrationApi.EnteredAsync(client, "27AAAAA0000A1Z5");

        using var response = await GstRegistrationApi.ChangeAsync(client, gstin, entered.Version);

        await GstRegistrationApi.AssertInvalidAsync(response, code, "gstin");
        Assert.Equivalent(entered, await GstRegistrationApi.ReadAsync(client), strict: true);
    }

    [Theory]
    [InlineData(null, "request.invalid")]
    [InlineData("not a version", "gst-registration.version-invalid")]
    public async Task Change_WithoutAVersionOrWithOneTheApiNeverIssued_Returns400KeyedByVersion(string? version, string code)
    {
        using var client = host.Administrator();
        await GstRegistrationApi.EnteredAsync(client, "27AAAAA0000A1Z5");

        using var response = await GstRegistrationApi.ChangeAsync(client, "08AAAAA0000A1Z5", version);

        await GstRegistrationApi.AssertInvalidAsync(response, code, "version");
    }

    [Fact]
    public async Task Change_FromAVersionThatChangedSince_Returns409AndKeepsTheLaterChange()
    {
        using var client = host.Administrator();
        var entered = await GstRegistrationApi.EnteredAsync(client, "27AAAAA0000A1Z5");
        await GstRegistrationApi.ChangedAsync(client, "08AAAAA0000A1Z5", entered.Version);

        using var stale = await GstRegistrationApi.ChangeAsync(client, "29AAAAA0000A1Z5", entered.Version);

        await GstRegistrationApi.AssertProblemAsync(stale, HttpStatusCode.Conflict, "concurrency.conflict");
        Assert.Equal("08AAAAA0000A1Z5", (await GstRegistrationApi.ReadAsync(client)).Gstin);
    }

    [Fact]
    public async Task Change_WhileNoNumberIsEntered_Returns404AndEntersNothing()
    {
        using var client = host.Administrator();
        var entered = await GstRegistrationApi.EnteredAsync(client, "27AAAAA0000A1Z5");
        await host.ClearRegistrationAsync();

        using var response = await GstRegistrationApi.ChangeAsync(client, "08AAAAA0000A1Z5", entered.Version);

        await GstRegistrationApi.AssertProblemAsync(response, HttpStatusCode.NotFound, "gst-registration.not-found");
        Assert.Null((await GstRegistrationApi.ReadAsync(client)).Gstin);
    }

    [Fact]
    public async Task Changes_OfTheNumberAndItsLetter_AreFiledUnderTheRegistrationAndNameTheLettersYear()
    {
        var objectId = Guid.CreateVersion7();
        using var administrator = host.Administrator();
        using var finance = await host.SignInAsync(new TestUser(objectId, "Meera Joshi", $"person.{objectId:N}@dewiride.test", [AppRoles.User]), "finance");
        var entered = await GstRegistrationApi.EnteredAsync(finance, "27AAAAA0000A1Z5");
        await GstRegistrationApi.EnteredLetterAsync(finance, "2026-27", "AD270326000000A");

        await GstRegistrationApi.ChangedAsync(finance, "08AAAAA0000A1Z5", entered.Version);

        var changes = (await GstRegistrationApi.ChangesByAsync(administrator, objectId)).Where(change => change.EntityType.StartsWith("finance.core.", StringComparison.Ordinal)).ToList();
        Assert.Equal(
            [
                (ChangeOperation.Created, "finance.core.gst-registrations", "08AAAAA0000A1Z5"),
                (ChangeOperation.Created, "finance.core.letters-of-undertaking", "2026-27"),
                (ChangeOperation.Updated, "finance.core.gst-registrations", "08AAAAA0000A1Z5"),
            ],
            changes.Select(change => (change.Operation, change.EntityType, change.EntityName)));
        Assert.All(changes, change => Assert.Equal((changes[0].EntityId, "finance.core.gst-registrations", "08AAAAA0000A1Z5"), (change.SubjectId, change.SubjectType, change.SubjectName)));
        Assert.Contains(new RecordedValue("financialYear", ChangeValueKind.Text, null, "2026-27"), changes[1].Changes);
        Assert.Equal(new RecordedValue("gstin", ChangeValueKind.Text, "27AAAAA0000A1Z5", "08AAAAA0000A1Z5"), Assert.Single(changes[2].Changes));
    }

    [Fact]
    public async Task Changes_OfALetterDeletedSince_StayWithItsYearAndWithoutAName()
    {
        var objectId = Guid.CreateVersion7();
        using var administrator = host.Administrator();
        using var finance = await host.SignInAsync(new TestUser(objectId, "Meera Joshi", $"person.{objectId:N}@dewiride.test", [AppRoles.User]), "finance");
        await GstRegistrationApi.EnteredAsync(finance, "27AAAAA0000A1Z5");
        await GstRegistrationApi.EnteredLetterAsync(finance, "2026-27", "AD270326000000A");

        using var deleted = await GstRegistrationApi.DeleteLetterAsync(finance, "2026-27");

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        var changes = (await GstRegistrationApi.ChangesByAsync(administrator, objectId)).Where(change => change.EntityType == "finance.core.letters-of-undertaking").ToList();
        Assert.Equal([(ChangeOperation.Created, null), (ChangeOperation.Deleted, null)], changes.Select(change => (change.Operation, change.EntityName)));
        Assert.Contains(new RecordedValue("financialYear", ChangeValueKind.Text, "2026-27", null), changes[1].Changes);
        Assert.Contains(new RecordedValue("number", ChangeValueKind.Text, "AD270326000000A", null), changes[1].Changes);
    }
}

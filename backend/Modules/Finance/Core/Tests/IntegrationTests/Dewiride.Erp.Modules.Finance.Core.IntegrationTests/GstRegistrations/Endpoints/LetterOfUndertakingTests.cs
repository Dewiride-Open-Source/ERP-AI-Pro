using System.Net;
using Dewiride.Erp.BuildingBlocks.Kernel.Time;
using Dewiride.Erp.Modules.Finance.Core.IntegrationTests.Shared;

namespace Dewiride.Erp.Modules.Finance.Core.IntegrationTests.GstRegistrations.Endpoints;

[Collection(CompanyRegistration.Name)]
public sealed class LetterOfUndertakingTests(FinanceHost host) : IAsyncLifetime
{
    private const string Number = "AD270326000000A";

    public async ValueTask InitializeAsync() => await host.ClearRegistrationAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Enter_LettersOfSeveralYears_KeepsOneAYearWithTheLatestFirst()
    {
        using var client = await WithANumberAsync();

        await GstRegistrationApi.EnteredLetterAsync(client, "2024-25", "AD270324000000A");
        await GstRegistrationApi.EnteredLetterAsync(client, "2026-27", " ad27 0326 000000a ");
        var entered = await GstRegistrationApi.EnteredLetterAsync(client, "2025-26", "AD270325000000A");

        Assert.Equal(
            [("2026-27", Number), ("2025-26", "AD270325000000A"), ("2024-25", "AD270324000000A")],
            entered.LettersOfUndertaking.Select(letter => (letter.FinancialYear, letter.Number)));
        Assert.Equivalent(entered, await GstRegistrationApi.ReadAsync(client), strict: true);
    }

    [Fact]
    public async Task Enter_SameIdempotencyKeyTwice_EntersTheLetterOnceAndReplaysTheAnswer()
    {
        using var client = await WithANumberAsync();
        var key = Guid.CreateVersion7().ToString();

        using var first = await GstRegistrationApi.EnterLetterAsync(client, "2026-27", Number, key);
        using var second = await GstRegistrationApi.EnterLetterAsync(client, "2026-27", Number, key);

        await GstRegistrationApi.AssertReplayedAsync(first, second);
        Assert.Equal(GstRegistrationApi.Path($"{GstRegistrationApi.LetterRoute}/2026-27"), second.Headers.Location);
        Assert.Single((await GstRegistrationApi.ReadAsync(client)).LettersOfUndertaking);
    }

    [Fact]
    public async Task Enter_WithoutAnIdempotencyKey_Returns400AndEntersNothing()
    {
        using var client = await WithANumberAsync();

        using var response = await client.PostAsJsonAsync(
            GstRegistrationApi.Path(GstRegistrationApi.LetterRoute),
            new { financialYear = "2026-27", number = Number },
            TestContext.Current.CancellationToken);

        await GstRegistrationApi.AssertProblemAsync(response, HttpStatusCode.BadRequest, "idempotency.key-missing");
        Assert.Empty((await GstRegistrationApi.ReadAsync(client)).LettersOfUndertaking);
    }

    [Fact]
    public async Task Enter_LetterOfAYearThatHasOne_Returns409AndKeepsTheFirst()
    {
        using var client = await WithANumberAsync();
        await GstRegistrationApi.EnteredLetterAsync(client, "2026-27", Number);

        using var second = await GstRegistrationApi.EnterLetterAsync(client, "2026-27", "AD270326000000B");

        await GstRegistrationApi.AssertProblemAsync(second, HttpStatusCode.Conflict, "concurrency.conflict");
        Assert.Equal(Number, Assert.Single((await GstRegistrationApi.ReadAsync(client)).LettersOfUndertaking).Number);
    }

    [Fact]
    public async Task Enter_LetterBeforeTheGstNumber_Returns409()
    {
        using var client = host.Administrator();

        using var response = await GstRegistrationApi.EnterLetterAsync(client, "2026-27", Number);

        await GstRegistrationApi.AssertProblemAsync(response, HttpStatusCode.Conflict, "letter-of-undertaking.no-registration");
    }

    [Fact]
    public async Task Enter_LetterOfTheYearsAroundThoseAllowed_AcceptsTheFirstAndTheNextYearOnly()
    {
        using var client = await WithANumberAsync();
        var next = FinancialYear.Current(TimeProvider.System).Next;

        await GstRegistrationApi.EnteredLetterAsync(client, "2017-18", Number);
        await GstRegistrationApi.EnteredLetterAsync(client, next.Label, Number);
        using var before = await GstRegistrationApi.EnterLetterAsync(client, "2016-17", Number);
        using var after = await GstRegistrationApi.EnterLetterAsync(client, next.Next.Label, Number);

        await GstRegistrationApi.AssertInvalidAsync(before, "letter-of-undertaking.year-out-of-range", "financialYear");
        await GstRegistrationApi.AssertInvalidAsync(after, "letter-of-undertaking.year-out-of-range", "financialYear");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("2026-2027")]
    public async Task Enter_LetterWithoutAYearOrWithALongerText_Returns400KeyedByTheYear(string? year)
    {
        using var client = await WithANumberAsync();

        using var response = await GstRegistrationApi.EnterLetterAsync(client, year, Number);

        await GstRegistrationApi.AssertInvalidAsync(response, "request.invalid", "financialYear");
    }

    [Fact]
    public async Task Change_LetterFromItsVersion_ChangesItsNumber()
    {
        using var client = await WithANumberAsync();
        var letter = Assert.Single((await GstRegistrationApi.EnteredLetterAsync(client, "2026-27", Number)).LettersOfUndertaking);

        var changed = Assert.Single((await GstRegistrationApi.ChangedLetterAsync(client, "2026-27", "AD270326000000B", letter.Version)).LettersOfUndertaking);

        Assert.Equal(("2026-27", "AD270326000000B"), (changed.FinancialYear, changed.Number));
        Assert.NotEqual(letter.Version, changed.Version);
        Assert.Equal(changed, Assert.Single((await GstRegistrationApi.ReadAsync(client)).LettersOfUndertaking));
    }

    [Fact]
    public async Task Change_LetterFromAVersionThatChangedSince_Returns409AndKeepsTheLaterChange()
    {
        using var client = await WithANumberAsync();
        var letter = Assert.Single((await GstRegistrationApi.EnteredLetterAsync(client, "2026-27", Number)).LettersOfUndertaking);
        await GstRegistrationApi.ChangedLetterAsync(client, "2026-27", "AD270326000000B", letter.Version);

        using var stale = await GstRegistrationApi.ChangeLetterAsync(client, "2026-27", "AD270326000000C", letter.Version);

        await GstRegistrationApi.AssertProblemAsync(stale, HttpStatusCode.Conflict, "concurrency.conflict");
        Assert.Equal("AD270326000000B", Assert.Single((await GstRegistrationApi.ReadAsync(client)).LettersOfUndertaking).Number);
    }

    [Theory]
    [InlineData(null, "request.invalid")]
    [InlineData("not a version", "letter-of-undertaking.version-invalid")]
    public async Task Change_LetterWithoutAVersionOrWithOneTheApiNeverIssued_Returns400KeyedByVersion(string? version, string code)
    {
        using var client = await WithANumberAsync();
        await GstRegistrationApi.EnteredLetterAsync(client, "2026-27", Number);

        using var response = await GstRegistrationApi.ChangeLetterAsync(client, "2026-27", "AD270326000000B", version);

        await GstRegistrationApi.AssertInvalidAsync(response, code, "version");
    }

    [Theory]
    [InlineData("2026")]
    [InlineData("2026-28")]
    public async Task EveryLetterRoute_YearThatIsNone_Returns400KeyedByTheYear(string year)
    {
        using var client = await WithANumberAsync();
        var letter = Assert.Single((await GstRegistrationApi.EnteredLetterAsync(client, "2026-27", Number)).LettersOfUndertaking);

        using var entered = await GstRegistrationApi.EnterLetterAsync(client, year, Number);
        using var changed = await GstRegistrationApi.ChangeLetterAsync(client, year, Number, letter.Version);
        using var deleted = await GstRegistrationApi.DeleteLetterAsync(client, year);

        await GstRegistrationApi.AssertInvalidAsync(entered, "letter-of-undertaking.year-invalid", "financialYear");
        await GstRegistrationApi.AssertInvalidAsync(changed, "letter-of-undertaking.year-invalid", "financialYear");
        await GstRegistrationApi.AssertInvalidAsync(deleted, "letter-of-undertaking.year-invalid", "financialYear");
    }

    [Theory]
    [InlineData(null, "request.invalid")]
    [InlineData("AD27*0326", "letter-of-undertaking.number-invalid")]
    public async Task EnterOrChange_LetterWithoutANumberOrWithAnotherCharacter_Returns400KeyedByNumber(string? number, string code)
    {
        using var client = await WithANumberAsync();
        var letter = Assert.Single((await GstRegistrationApi.EnteredLetterAsync(client, "2026-27", Number)).LettersOfUndertaking);

        using var entered = await GstRegistrationApi.EnterLetterAsync(client, "2025-26", number);
        using var changed = await GstRegistrationApi.ChangeLetterAsync(client, "2026-27", number, letter.Version);

        await GstRegistrationApi.AssertInvalidAsync(entered, code, "number");
        await GstRegistrationApi.AssertInvalidAsync(changed, code, "number");
        Assert.Equal(letter, Assert.Single((await GstRegistrationApi.ReadAsync(client)).LettersOfUndertaking));
    }

    [Fact]
    public async Task ChangeOrDelete_LetterThatIsGone_Returns404()
    {
        using var client = await WithANumberAsync();
        var letter = Assert.Single((await GstRegistrationApi.EnteredLetterAsync(client, "2026-27", Number)).LettersOfUndertaking);
        using (var deleted = await GstRegistrationApi.DeleteLetterAsync(client, "2026-27"))
        {
            Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        }

        using var changed = await GstRegistrationApi.ChangeLetterAsync(client, "2026-27", Number, letter.Version);
        using var again = await GstRegistrationApi.DeleteLetterAsync(client, "2026-27");

        await GstRegistrationApi.AssertProblemAsync(changed, HttpStatusCode.NotFound, "letter-of-undertaking.not-found");
        await GstRegistrationApi.AssertProblemAsync(again, HttpStatusCode.NotFound, "letter-of-undertaking.not-found");
    }

    private async Task<HttpClient> WithANumberAsync()
    {
        var client = host.Administrator();
        await GstRegistrationApi.EnteredAsync(client, "27AAAAA0000A1Z5");

        return client;
    }
}

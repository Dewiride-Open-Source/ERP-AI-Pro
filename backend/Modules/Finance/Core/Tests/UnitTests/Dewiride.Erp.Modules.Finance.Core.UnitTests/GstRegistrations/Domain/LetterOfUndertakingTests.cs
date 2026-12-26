using System.Globalization;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Kernel.Time;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Domain;

namespace Dewiride.Erp.Modules.Finance.Core.UnitTests.GstRegistrations.Domain;

public sealed class LetterOfUndertakingTests
{
    private static readonly FinancialYear Current = new(2026);

    [Theory]
    [InlineData("AD270326000000A", "AD270326000000A")]
    [InlineData(" ad27 0326 000000a ", "AD270326000000A")]
    [InlineData("LUT/27/2026-27", "LUT/27/2026-27")]
    public void Enter_NumberInAnyGroupingAndCase_KeepsItTidyForTheYear(string typed, string kept)
    {
        var result = Enter("2026-27", typed);

        Assert.True(result.IsSuccess);
        Assert.Equal(kept, result.Value.Number);
        Assert.Equal(Current, result.Value.FinancialYear);
        Assert.Equal(GstRegistration.CompanyId, result.Value.RegistrationId);
        Assert.Equal(7, result.Value.Id.Value.Version);
    }

    [Theory]
    [InlineData("2017-18")]
    [InlineData("2027-28")]
    public void Enter_FirstYearOfGstOrTheNextYear_IsAllowed(string year)
    {
        Assert.True(Enter(year, "AD270326000000A").IsSuccess);
    }

    [Theory]
    [InlineData("2016-17")]
    [InlineData("2028-29")]
    public void Enter_YearBeforeGstOrAfterTheNext_FailsWithYearOutOfRangeNamingTheYearsAllowed(string year)
    {
        var error = Enter(year, "AD270326000000A").Error;

        AssertRefused("letter-of-undertaking.year-out-of-range", nameof(LetterOfUndertaking.FinancialYear), error);
        Assert.Contains("from 2017-18 to 2027-28", error!.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Enter_WithoutANumber_FailsWithNumberRequired(string? typed)
    {
        AssertRefused("letter-of-undertaking.number-required", nameof(LetterOfUndertaking.Number), Enter("2026-27", typed).Error);
    }

    [Theory]
    [InlineData("AD27_0326")]
    [InlineData("AD27.0326")]
    [InlineData("एडी270326")]
    public void Enter_NumberWithAnotherCharacter_FailsWithNumberInvalid(string typed)
    {
        AssertRefused("letter-of-undertaking.number-invalid", nameof(LetterOfUndertaking.Number), Enter("2026-27", typed).Error);
    }

    [Fact]
    public void Enter_NumberOfTheLimitWithSpacesBetween_IsKeptAndOneLongerIsRefused()
    {
        var longest = new string('7', LetterOfUndertaking.NumberMaxLength);

        Assert.Equal(longest, Enter("2026-27", $"{longest[..10]} {longest[10..]}").Value.Number);
        AssertRefused("letter-of-undertaking.number-invalid", nameof(LetterOfUndertaking.Number), Enter("2026-27", longest + "7").Error);
    }

    [Fact]
    public void Renumber_NumberWithAnotherCharacter_KeepsTheNumberAsItWas()
    {
        var letter = Enter("2026-27", "AD270326000000A").Value;

        var result = letter.Renumber("AD27*");

        AssertRefused("letter-of-undertaking.number-invalid", nameof(LetterOfUndertaking.Number), result.Error);
        Assert.Equal("AD270326000000A", letter.Number);
    }

    private static Result<LetterOfUndertaking> Enter(string year, string? number) =>
        LetterOfUndertaking.Enter(GstRegistration.CompanyId, FinancialYear.Parse(year, CultureInfo.InvariantCulture), number, Current);

    private static void AssertRefused(string code, string member, Error? error)
    {
        Assert.NotNull(error);
        Assert.Equal(code, error.Code);
        Assert.Equal(member, Assert.Single(error.Fields.Keys));
    }
}

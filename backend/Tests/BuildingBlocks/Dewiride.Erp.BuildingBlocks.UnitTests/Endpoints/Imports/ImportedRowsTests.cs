using System.ComponentModel.DataAnnotations;
using Dewiride.Erp.BuildingBlocks.Endpoints.Errors;
using Dewiride.Erp.BuildingBlocks.Endpoints.Imports;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Endpoints.Imports;

public sealed class ImportedRowsTests
{
    private const int MaxRows = 3;

    [Fact]
    public void Refuse_RowsThatKeepEveryRule_IsNull()
    {
        Assert.Null(ImportedRows.Refuse("items", [new Item("Pen", 1), new Item("Ink", 9)], MaxRows));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(MaxRows + 1)]
    public void Refuse_NumberOfRowsOutOfRange_NamesTheListAloneWithoutReadingItsRows(int? count)
    {
        var rows = count is { } number ? Enumerable.Repeat(new Item(Name: null, Count: null), number).ToList() : null;

        var refusal = ImportedRows.Refuse("items", rows, MaxRows);

        AssertInvalid(refusal, ("items", "An import holds 1 to 3 rows."));
    }

    [Fact]
    public void Refuse_EmptyRowsAndBrokenRules_KeysEachProblemByItsRowAndItsMember()
    {
        var refusal = ImportedRows.Refuse("items", [new Item("Pen", 1), null, new Item(Name: null, Count: 12)], MaxRows);

        AssertInvalid(
            refusal,
            ("items[1]", "No row of an import may be empty."),
            ("items[2].count", "Between 1 and 9."),
            ("items[2].name", "A name is needed."));
    }

    [Fact]
    public void Refuse_RuleOfARowAsAWhole_KeysItsProblemByTheRow()
    {
        var refusal = ImportedRows.Refuse("spans", [new Span(1, 2), new Span(2, 1)], MaxRows);

        AssertInvalid(refusal, ("spans[1]", "The first is after the last."));
    }

    private static void AssertInvalid(Error? refusal, params (string Key, string Message)[] expected)
    {
        Assert.NotNull(refusal);
        Assert.Equal((ProblemTypes.RequestInvalid, ErrorKind.Validation), (refusal.Code, refusal.Kind));
        Assert.Equal(expected, refusal.Fields.OrderBy(field => field.Key, StringComparer.Ordinal).Select(field => (field.Key, Assert.Single(field.Value))));
    }

    private sealed record Item(
        [property: Required(ErrorMessage = "A name is needed.")] string? Name,
        [property: Range(1, 9, ErrorMessage = "Between 1 and 9.")] int? Count);

    private sealed record Span(int First, int Last) : IValidatableObject
    {
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
            First > Last ? [new ValidationResult("The first is after the last.")] : [];
    }
}

using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using Dewiride.Erp.BuildingBlocks.Endpoints.Errors;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.BuildingBlocks.Endpoints.Imports;

// The framework's validation walks every row of a body before it looks at their number, so a route that takes the rows of a
// file switches it off and asks here: for the number of the rows and the empty ones first, then for the rules of each row,
// keyed as the framework keys them.
public static class ImportedRows
{
    public static Error? Refuse<TRow>(string member, IReadOnlyList<TRow?>? rows, int maxRows)
        where TRow : class
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(member);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxRows, 1);

        var problems = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (rows is null || rows.Count == 0 || rows.Count > maxRows)
        {
            problems[member] = [string.Create(CultureInfo.InvariantCulture, $"An import holds 1 to {maxRows:N0} rows.")];
        }
        else
        {
            for (var index = 0; index < rows.Count; index++)
            {
                Check(rows[index], string.Create(CultureInfo.InvariantCulture, $"{member}[{index}]"), problems);
            }
        }

        return problems.Count == 0 ? null : Error.Validation(ProblemTypes.RequestInvalid, "One or more validation errors occurred.", problems);
    }

    private static void Check(object? row, string path, Dictionary<string, string[]> problems)
    {
        if (row is null)
        {
            problems[path] = ["No row of an import may be empty."];
            return;
        }

        var results = new List<ValidationResult>();
        Validator.TryValidateObject(row, new ValidationContext(row), results, validateAllProperties: true);
        foreach (var result in results)
        {
            foreach (var key in result.MemberNames.Select(name => $"{path}.{JsonNamingPolicy.CamelCase.ConvertName(name)}").DefaultIfEmpty(path))
            {
                problems[key] = [result.ErrorMessage ?? "The value is not valid."];
            }
        }
    }
}

using System.Collections;
using System.ComponentModel.DataAnnotations;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Endpoints;

// The framework's validation checks the rules of every row of a list and passes over a row that is null.
[AttributeUsage(AttributeTargets.Property)]
internal sealed class NoEmptyRowsAttribute() : ValidationAttribute("No row may be empty.")
{
    public override bool IsValid(object? value) => value is not IEnumerable rows || rows.Cast<object?>().All(row => row is not null);
}

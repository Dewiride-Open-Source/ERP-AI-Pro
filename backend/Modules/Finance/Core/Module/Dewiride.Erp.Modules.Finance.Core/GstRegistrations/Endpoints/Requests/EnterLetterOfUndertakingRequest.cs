using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Application;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Endpoints.Requests;

public sealed record EnterLetterOfUndertakingRequest(
    [property: Description("Financial year the letter is for, written like 2026-27.")]
    [property: Required]
    [property: StringLength(GstRegistrationLimits.FinancialYearLength)]
    string? FinancialYear,
    [property: Description("Number of the letter of undertaking: the reference number (ARN) the GST portal gave it. Spaces are left out and letters are kept as capitals.")]
    [property: Required]
    [property: StringLength(GstRegistrationLimits.LetterNumberInputMaxLength)]
    string? Number);

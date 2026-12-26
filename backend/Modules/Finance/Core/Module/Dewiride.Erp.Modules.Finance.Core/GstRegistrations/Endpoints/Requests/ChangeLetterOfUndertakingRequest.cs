using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Application;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Endpoints.Requests;

public sealed record ChangeLetterOfUndertakingRequest(
    [property: Description("Number of the letter of undertaking: the reference number (ARN) the GST portal gave it. Spaces are left out and letters are kept as capitals.")]
    [property: Required]
    [property: StringLength(GstRegistrationLimits.LetterNumberInputMaxLength)]
    string? Number,
    [property: Description("Version of the letter the change was made from, as the API last returned it.")]
    [property: Required]
    [property: StringLength(GstRegistrationLimits.VersionMaxLength)]
    string? Version);

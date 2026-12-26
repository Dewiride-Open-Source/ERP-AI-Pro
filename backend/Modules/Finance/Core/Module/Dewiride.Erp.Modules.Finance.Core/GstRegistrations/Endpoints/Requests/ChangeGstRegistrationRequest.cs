using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Application;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Endpoints.Requests;

public sealed record ChangeGstRegistrationRequest(
    [property: Description("GSTIN of the company, whose first two digits name its State.")]
    [property: Required]
    [property: StringLength(GstRegistrationLimits.GstinInputMaxLength)]
    string? Gstin,
    [property: Description("Version of the registration the change was made from, as the API last returned it.")]
    [property: Required]
    [property: StringLength(GstRegistrationLimits.VersionMaxLength)]
    string? Version);

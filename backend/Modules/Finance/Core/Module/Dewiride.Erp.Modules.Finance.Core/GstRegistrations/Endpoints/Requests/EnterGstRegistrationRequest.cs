using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Application;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Endpoints.Requests;

public sealed record EnterGstRegistrationRequest(
    [property: Description("GSTIN of the company, whose first two digits name its State.")]
    [property: Required]
    [property: StringLength(GstRegistrationLimits.GstinInputMaxLength)]
    string? Gstin);

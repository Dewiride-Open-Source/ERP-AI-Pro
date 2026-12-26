using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Domain;

internal static class GstRegistrationErrors
{
    public const string VersionMember = "Version";

    public static readonly Error GstinRequired = Field("gst-registration.gstin-required", nameof(GstRegistration.Gstin), "The company's GST number must not be empty.");

    public static readonly Error GstinInvalid = Field("gst-registration.gstin-invalid", nameof(GstRegistration.Gstin), "A GSTIN has 15 characters: the two digits of its State code, then 13 letters or digits.");

    public static readonly Error GstinStateUnknown = Field("gst-registration.gstin-state-unknown", nameof(GstRegistration.Gstin), "The first two digits of the GSTIN are the GST code of no State or Union Territory today.");

    public static readonly Error VersionInvalid = Field("gst-registration.version-invalid", VersionMember, "The version is not one the API issued for the GST registration.");

    public static readonly Error NotFound = Error.NotFound("gst-registration.not-found", "The company's GST number is not entered yet.");

    private static Error Field(string code, string member, string message) =>
        Error.Validation(code, message, new Dictionary<string, string[]>(StringComparer.Ordinal) { [member] = [message] });
}

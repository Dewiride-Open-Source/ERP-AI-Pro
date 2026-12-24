namespace Dewiride.Erp.BuildingBlocks.Email.Options;

// The origin people open the ERP at, which the sign-in settings hold and validate; the links of an email lead there.
internal sealed class WebOriginOptions
{
    public const string SectionName = "Erp:Platform:Identity";

    public string? WebOrigin { get; set; }
}

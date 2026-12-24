namespace Dewiride.Erp.BuildingBlocks.Email;

// Read once, so a change needs an API restart.
public sealed class EmailOptions
{
    public const string SectionName = "Erp:Platform:Email";

    public const int SenderNameMaxLength = 64;

    public EmailDelivery Delivery { get; set; }

    public string? SenderAddress { get; set; }

    public string? SenderName { get; set; }
}

namespace Dewiride.Erp.BuildingBlocks.Email.Log;

public sealed record EmailDeliveryDetails(EmailDelivery Delivery, string? SenderAddress, string? SenderName, string? Folder);

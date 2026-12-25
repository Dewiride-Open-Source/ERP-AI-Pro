namespace Dewiride.Erp.BuildingBlocks.Email;

// None sends nothing and queues nothing, and Microsoft365 sends from the company's mailbox through Microsoft Graph.
public enum EmailDelivery
{
    None = 0,
    Microsoft365 = 1,
}

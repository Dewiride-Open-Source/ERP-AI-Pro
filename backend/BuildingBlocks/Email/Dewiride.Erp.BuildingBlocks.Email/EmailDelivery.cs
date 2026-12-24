namespace Dewiride.Erp.BuildingBlocks.Email;

// None sends nothing and queues nothing, Folder writes each email as a file on the computer the API runs on, and Microsoft365
// sends it from the company's mailbox through Microsoft Graph.
public enum EmailDelivery
{
    None = 0,
    Folder = 1,
    Microsoft365 = 2,
}

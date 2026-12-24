namespace Dewiride.Erp.BuildingBlocks.Email.Content;

public sealed record EmailList(IReadOnlyList<EmailListItem> Items) : EmailBlock;

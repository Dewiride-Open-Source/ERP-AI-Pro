namespace Dewiride.Erp.BuildingBlocks.Email.Content;

// The path is a page of the ERP, such as /platform/approvals, and makes the item's text a link to it.
public sealed record EmailListItem(string Text, string? Detail = null, string? Path = null);

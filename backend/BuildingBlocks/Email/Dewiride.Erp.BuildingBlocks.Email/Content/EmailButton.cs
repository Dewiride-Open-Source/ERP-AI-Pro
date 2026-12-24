namespace Dewiride.Erp.BuildingBlocks.Email.Content;

// The path is a page of the ERP, such as /platform/approvals.
public sealed record EmailButton(string Label, string Path) : EmailBlock;

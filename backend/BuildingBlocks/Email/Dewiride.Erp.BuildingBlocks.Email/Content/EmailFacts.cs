namespace Dewiride.Erp.BuildingBlocks.Email.Content;

public sealed record EmailFacts(IReadOnlyList<EmailFact> Facts) : EmailBlock;

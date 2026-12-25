namespace Dewiride.Erp.BuildingBlocks.Email.Content;

// What an email says, as text and structure: the template gives every email of the ERP the same look and escapes every value, so
// a name or a title never reaches the message as HTML. The area is the part of the ERP the email comes from, by the name the menu
// gives it.
public sealed record EmailContent(string Area, string Heading, IReadOnlyList<EmailBlock> Blocks);

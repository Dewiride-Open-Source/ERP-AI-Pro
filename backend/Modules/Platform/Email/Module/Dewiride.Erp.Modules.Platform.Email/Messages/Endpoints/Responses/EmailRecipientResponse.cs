namespace Dewiride.Erp.Modules.Platform.Email.Messages.Endpoints.Responses;

/// <summary>Someone an email goes to.</summary>
/// <param name="Name">Name the email addresses them by.</param>
/// <param name="Address">Email address the email goes to.</param>
internal sealed record EmailRecipientResponse(string Name, string Address);

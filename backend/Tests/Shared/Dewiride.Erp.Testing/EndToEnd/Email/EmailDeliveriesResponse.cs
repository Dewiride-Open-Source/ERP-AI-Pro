namespace Dewiride.Erp.Testing.EndToEnd.Email;

// The emails that were due and handed to the mail service, whatever it answered.
public sealed record EmailDeliveriesResponse(IReadOnlyList<Guid> Ids);

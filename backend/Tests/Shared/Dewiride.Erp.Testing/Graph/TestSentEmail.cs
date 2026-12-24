using Dewiride.Erp.BuildingBlocks.Email.Delivery;
using Dewiride.Erp.BuildingBlocks.Email.Domain;

namespace Dewiride.Erp.Testing.Graph;

public sealed record TestSentEmail(IReadOnlyList<EmailRecipient> Recipients, string Subject, string Html, IReadOnlyList<OutgoingAttachment> Attachments);

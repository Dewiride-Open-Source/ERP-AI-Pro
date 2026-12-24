using Dewiride.Erp.BuildingBlocks.Email;

namespace Dewiride.Erp.Modules.Platform.Email.Messages.Endpoints.Responses;

/// <summary>How this ERP sends its emails.</summary>
/// <param name="Delivery">Whether the ERP sends no email, writes each one as a file into a folder, as on a developer's computer, or sends through Microsoft 365.</param>
/// <param name="SenderAddress">Email address the emails come from; null when the ERP sends none.</param>
/// <param name="SenderName">Name the emails come from; null when the ERP sends none.</param>
/// <param name="Folder">Folder on the server that receives the files; null unless the emails are written as files.</param>
internal sealed record EmailDeliveryResponse(EmailDelivery Delivery, string? SenderAddress, string? SenderName, string? Folder);

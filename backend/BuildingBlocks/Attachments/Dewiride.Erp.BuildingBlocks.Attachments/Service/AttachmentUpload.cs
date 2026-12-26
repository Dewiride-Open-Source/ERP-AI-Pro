using Dewiride.Erp.BuildingBlocks.Attachments.Records;

namespace Dewiride.Erp.BuildingBlocks.Attachments.Service;

// A file that belongs to no record stands in the general list, which every employee may open, so whoever stores a file says which it is.
public sealed record AttachmentUpload(string? FileName, string? ContentType, Stream Content, OwningRecord? Record);

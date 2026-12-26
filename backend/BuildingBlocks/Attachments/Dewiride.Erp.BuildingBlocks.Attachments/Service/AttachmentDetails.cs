using Dewiride.Erp.BuildingBlocks.Attachments.Domain;
using Dewiride.Erp.BuildingBlocks.Attachments.Records;

namespace Dewiride.Erp.BuildingBlocks.Attachments.Service;

public sealed record AttachmentDetails(
    AttachmentId Id,
    string FileName,
    string ContentType,
    long SizeBytes,
    string Sha256,
    AttachmentScanStatus ScanStatus,
    OwningRecord? Record,
    DateTimeOffset CreatedAt,
    Guid CreatedBy);

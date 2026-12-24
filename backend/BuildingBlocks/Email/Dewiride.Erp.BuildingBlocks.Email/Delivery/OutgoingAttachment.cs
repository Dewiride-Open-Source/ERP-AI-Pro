namespace Dewiride.Erp.BuildingBlocks.Email.Delivery;

public sealed record OutgoingAttachment(string FileName, string ContentType, ReadOnlyMemory<byte> Content);

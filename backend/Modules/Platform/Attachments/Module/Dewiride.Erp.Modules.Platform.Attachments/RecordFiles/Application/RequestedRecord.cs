namespace Dewiride.Erp.Modules.Platform.Attachments.RecordFiles.Application;

// The record a request names, and which permissions the person asking holds; the record's own module decides by them.
internal sealed record RequestedRecord(string Type, Guid Id, Func<string, bool> CallerHolds);

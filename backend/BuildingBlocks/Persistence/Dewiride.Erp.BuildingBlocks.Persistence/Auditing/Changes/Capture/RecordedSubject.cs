using Microsoft.EntityFrameworkCore.Metadata;

namespace Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes.Capture;

// The record a row's changes are filed under: the one its foreign key names, whose change key is known, or the one whose change key
// and id the row holds.
internal sealed record RecordedSubject(IProperty IdProperty, string? Key, IProperty? KeyProperty);

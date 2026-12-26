using Dewiride.Erp.BuildingBlocks.Persistence.Versioning;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Application;

internal static class EngagementLimits
{
    public const int NameMaxLength = EngagementTerms.NameMaxLength;

    public const int OrderNumberMaxLength = EngagementTerms.OrderNumberMaxLength;

    public const int MaxReminderDays = EngagementTerms.MaxReminderDays;

    public const int MaxRates = 100;

    public const int MaxMilestones = 100;

    public const int VersionMaxLength = RecordVersion.InputMaxLength;
}

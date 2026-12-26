using Dewiride.Erp.BuildingBlocks.Kernel.Time;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Engagements.Endpoints;

// What a caller sends of a contract: running today and complete for the way it is billed.
internal sealed record EngagementBody
{
    public static readonly DateOnly FirstDay = IndianStandardTime.Today(TimeProvider.System).AddDays(-30);

    public static readonly DateOnly LastDay = FirstDay.AddDays(180);

    public string? Name { get; init; } = "Website rebuild";

    public DateOnly? StartsOn { get; init; } = FirstDay;

    public DateOnly? EndsOn { get; init; } = LastDay;

    public required string Billing { get; init; }

    public decimal? Amount { get; init; }

    public IReadOnlyList<RateBody>? Rates { get; init; }

    public IReadOnlyList<MilestoneBody>? Milestones { get; init; }

    public string? OrderNumber { get; init; }

    public DateOnly? OrderDate { get; init; }

    public required Guid ResponsibleId { get; init; }

    public int? ReminderDays { get; init; }

    public static EngagementBody FixedPrice(Guid responsible) => new() { Billing = "fixedPrice", Amount = 250_000m, ResponsibleId = responsible };

    public static EngagementBody Monthly(Guid responsible) => new() { Billing = "monthly", Amount = 40_000.50m, ResponsibleId = responsible };

    public static EngagementBody TimeWorked(Guid responsible, params IReadOnlyList<RateBody> rates) => new() { Billing = "timeWorked", Rates = rates, ResponsibleId = responsible };

    public static EngagementBody InMilestones(Guid responsible, params IReadOnlyList<MilestoneBody> milestones) => new() { Billing = "milestones", Milestones = milestones, ResponsibleId = responsible };
}

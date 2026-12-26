namespace Dewiride.Erp.Modules.Clients.Core.Contracts.Engagements;

// What the client pays for: the time worked, by the rate of each designation; the whole of the work at one price; every month of it;
// or each of its milestones.
public enum EngagementBilling
{
    TimeWorked = 1,
    FixedPrice = 2,
    Monthly = 3,
    Milestones = 4,
}

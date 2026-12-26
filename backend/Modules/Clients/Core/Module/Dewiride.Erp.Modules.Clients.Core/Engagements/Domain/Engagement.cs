using Dewiride.Erp.BuildingBlocks.Kernel.Domain;
using Dewiride.Erp.BuildingBlocks.Kernel.Monetary;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Milestones;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Rates;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Domain;

// A contract with a client: when it starts and ends, how it is billed and for how much, the client's order for it
// and the person of the company who is responsible for it. Its amounts stay in the currency the client had when the contract was added,
// because a client that is billed in another currency later does not change what was agreed before.
internal sealed class Engagement : AggregateRoot<EngagementId>, IAuditable, ISoftDeletable, IVersioned
{
    private readonly List<EngagementRate> _rates = [];

    private readonly List<EngagementMilestone> _milestones = [];

    private Engagement(EngagementId id)
        : base(id)
    {
    }

    public ClientId ClientId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public DateOnly StartsOn { get; private set; }

    public DateOnly? EndsOn { get; private set; }

    public BillingMethod Billing { get; private set; }

    public Currency Currency { get; private set; }

    public Money? Amount { get; private set; }

    public IReadOnlyList<EngagementRate> Rates => _rates;

    public IReadOnlyList<EngagementMilestone> Milestones => _milestones;

    public string? OrderNumber { get; private set; }

    public DateOnly? OrderDate { get; private set; }

    public Guid ResponsibleId { get; private set; }

    public int? ReminderDays { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public Guid CreatedBy { get; private set; }

    public DateTimeOffset? ModifiedAt { get; private set; }

    public Guid? ModifiedBy { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset? DeletedAt { get; private set; }

    public Guid? DeletedBy { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public static Result<Engagement> Agree(ClientId client, EngagementTerms terms)
    {
        ArgumentNullException.ThrowIfNull(terms);

        var engagement = new Engagement(EngagementId.Create()) { ClientId = client, Currency = terms.Currency };
        var described = engagement.Describe(terms);

        return described.IsFailure ? described.Error! : engagement;
    }

    // Answers the rates and milestones the terms leave out: neither can be without its contract, so the caller deletes them.
    public Result<LeftOutParts> Describe(EngagementTerms terms)
    {
        ArgumentNullException.ThrowIfNull(terms);
        if (terms.Currency != Currency)
        {
            throw new ArgumentException($"The contract is in {Currency}, not in {terms.Currency}.", nameof(terms));
        }

        var kept = new HashSet<EngagementMilestoneId>();
        for (var index = 0; index < terms.Milestones.Count; index++)
        {
            if (terms.Milestones[index].Id is { } id && (!_milestones.Exists(milestone => milestone.Id == id) || !kept.Add(id)))
            {
                return EngagementErrors.MilestoneUnknown(index);
            }
        }

        Name = terms.Name;
        StartsOn = terms.StartsOn;
        EndsOn = terms.EndsOn;
        Billing = terms.Billing;
        Amount = terms.Amount;
        OrderNumber = terms.OrderNumber;
        OrderDate = terms.OrderDate;
        ResponsibleId = terms.ResponsibleId;
        ReminderDays = terms.ReminderDays;

        return new LeftOutParts(Reprice(terms.Rates), Replan(terms.Milestones, kept));
    }

    private List<EngagementRate> Reprice(IReadOnlyList<AgreedRate> agreed)
    {
        var leftOut = _rates.FindAll(rate => !agreed.Any(one => one.IsOf(rate)));
        _rates.RemoveAll(leftOut.Contains);
        foreach (var one in agreed)
        {
            if (_rates.Find(one.IsOf) is { } rate)
            {
                rate.Reprice(one);
            }
            else
            {
                _rates.Add(EngagementRate.Agree(Id, one));
            }
        }

        return leftOut;
    }

    private List<EngagementMilestone> Replan(IReadOnlyList<AgreedMilestone> agreed, HashSet<EngagementMilestoneId> kept)
    {
        var leftOut = _milestones.FindAll(milestone => !kept.Contains(milestone.Id));
        _milestones.RemoveAll(leftOut.Contains);
        foreach (var one in agreed)
        {
            if (_milestones.Find(milestone => milestone.Id == one.Id) is { } milestone)
            {
                milestone.Describe(one);
            }
            else
            {
                _milestones.Add(EngagementMilestone.Agree(Id, one));
            }
        }

        return leftOut;
    }
}

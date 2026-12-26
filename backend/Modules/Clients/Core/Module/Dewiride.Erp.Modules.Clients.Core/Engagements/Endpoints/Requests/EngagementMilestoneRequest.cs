using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Application;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Endpoints.Requests;

public sealed record EngagementMilestoneRequest(
    [property: Description("Identifier of a milestone the contract already has; absent for a new one.")]
    Guid? Id,
    [property: Description("Name of the milestone.")]
    [property: Required]
    [property: StringLength(EngagementLimits.NameMaxLength)]
    string? Name,
    [property: Description("Amount of the milestone in the currency of the contract, more than 0, with at most the decimal places of the currency.")]
    [property: Required]
    decimal? Amount,
    [property: Description("Day the milestone is expected to be reached.")]
    [property: Required]
    DateOnly? ExpectedOn);

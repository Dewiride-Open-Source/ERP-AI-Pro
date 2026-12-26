using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Engagements;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Endpoints.Requests;

public sealed record EngagementRateRequest(
    [property: Description("Identifier of the designation the rate is for.")]
    [property: Required]
    Guid? DesignationId,
    [property: Description("What the amount pays for: an hour or a day worked.")]
    [property: EnumDataType(typeof(EngagementRateUnit))]
    EngagementRateUnit Unit,
    [property: Description("Amount for the unit in the currency of the contract, more than 0, with at most the decimal places of the currency.")]
    [property: Required]
    decimal? Amount,
    [property: Description("Day the rate applies from, until the next rate of the designation; a day of the contract, on which the designation has no other rate.")]
    [property: Required]
    DateOnly? EffectiveFrom);

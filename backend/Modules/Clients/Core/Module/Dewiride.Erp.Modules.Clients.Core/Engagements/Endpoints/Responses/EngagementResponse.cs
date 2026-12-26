using Dewiride.Erp.Modules.Clients.Core.Contracts.Engagements;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Endpoints.Responses;

/// <summary>A contract with a client.</summary>
/// <param name="Id">Identifier of the contract.</param>
/// <param name="Name">Name of the contract.</param>
/// <param name="StartsOn">First day of the contract.</param>
/// <param name="EndsOn">Last day of the contract; null while no end is agreed.</param>
/// <param name="State">Whether the contract has not started, is running or has ended, today by India's time.</param>
/// <param name="Billing">What the client pays for.</param>
/// <param name="Currency">ISO 4217 code of the currency of every amount of the contract, the client's when the contract was added.</param>
/// <param name="Amount">The price of fixedPrice or the amount a month of monthly; null for the other two.</param>
/// <param name="Rates">The rates of timeWorked, by designation and then by the day each applies from; empty for the others.</param>
/// <param name="Milestones">The milestones of milestones, the earliest expected first; empty for the others.</param>
/// <param name="OrderNumber">Number of the client's order for the contract; null when none is recorded.</param>
/// <param name="OrderDate">Date of the client's order; null when none is recorded.</param>
/// <param name="ResponsibleId">Identifier of the person responsible for the contract.</param>
/// <param name="ResponsibleName">Name of the person responsible; null when the ERP keeps no record of them.</param>
/// <param name="ResponsibleActive">Whether the person responsible can sign in; when not, the administrators get the email about the end in their place.</param>
/// <param name="ReminderDays">Days before the last day on which the email about the end is sent; null when none is wanted.</param>
/// <param name="Version">Version of the contract, which a change names to be refused when the contract changed since.</param>
internal sealed record EngagementResponse(
    Guid Id,
    string Name,
    DateOnly StartsOn,
    DateOnly? EndsOn,
    EngagementState State,
    EngagementBilling Billing,
    string Currency,
    decimal? Amount,
    IReadOnlyList<EngagementRateResponse> Rates,
    IReadOnlyList<EngagementMilestoneResponse> Milestones,
    string? OrderNumber,
    DateOnly? OrderDate,
    Guid ResponsibleId,
    string? ResponsibleName,
    bool ResponsibleActive,
    int? ReminderDays,
    string Version);

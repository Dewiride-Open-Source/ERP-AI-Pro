using Dewiride.Erp.Modules.Clients.Core.Contracts.Engagements;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Endpoints.Responses;

/// <summary>A contract with a client, as the list shows it.</summary>
/// <param name="Id">Identifier of the contract.</param>
/// <param name="Name">Name of the contract.</param>
/// <param name="StartsOn">First day of the contract.</param>
/// <param name="EndsOn">Last day of the contract; null while no end is agreed.</param>
/// <param name="State">Whether the contract has not started, is running or has ended, today by India's time.</param>
/// <param name="Billing">What the client pays for.</param>
/// <param name="Currency">ISO 4217 code of the currency of the contract.</param>
/// <param name="Amount">The price of the contract, its amount a month, or its milestones added up; null for a contract billed by the time worked.</param>
/// <param name="ResponsibleName">Name of the person responsible for the contract; null when the ERP keeps no record of them.</param>
internal sealed record EngagementSummaryResponse(
    Guid Id,
    string Name,
    DateOnly StartsOn,
    DateOnly? EndsOn,
    EngagementState State,
    EngagementBilling Billing,
    string Currency,
    decimal? Amount,
    string? ResponsibleName);

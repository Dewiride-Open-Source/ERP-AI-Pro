using Dewiride.Erp.BuildingBlocks.Kernel.Time;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Application;

// Gstin, StateCode, StateName and Version are null until somebody enters the company's GST number.
internal sealed record GstRegistrationDetails(
    string? Gstin,
    string? StateCode,
    string? StateName,
    FinancialYear CurrentFinancialYear,
    IReadOnlyList<LetterOfUndertakingDetails> LettersOfUndertaking,
    string? Version);

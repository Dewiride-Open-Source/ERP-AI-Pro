namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Endpoints.Responses;

/// <summary>The letter of undertaking of one financial year.</summary>
/// <param name="FinancialYear">The financial year, such as 2026-27.</param>
/// <param name="Number">Number of the letter: the reference number (ARN) the GST portal gave it.</param>
/// <param name="Version">Version of the letter, which a change names to be refused when the letter changed since.</param>
internal sealed record LetterOfUndertakingResponse(string FinancialYear, string Number, string Version);

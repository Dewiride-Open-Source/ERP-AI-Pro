namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Endpoints.Responses;

/// <summary>The company's own registration under GST, with its letters of undertaking.</summary>
/// <param name="Gstin">GSTIN of the company; null until somebody enters it.</param>
/// <param name="StateCode">GST code of the company's State, the first two digits of the GSTIN.</param>
/// <param name="StateName">Name of that State or Union Territory today.</param>
/// <param name="CurrentFinancialYear">Financial year of today in India, such as 2026-27.</param>
/// <param name="LettersOfUndertaking">The letters of undertaking, the latest financial year first.</param>
/// <param name="Version">Version of the registration, which a change of the GSTIN names to be refused when it changed since; null until the GSTIN is entered.</param>
internal sealed record GstRegistrationResponse(
    string? Gstin,
    string? StateCode,
    string? StateName,
    string CurrentFinancialYear,
    IReadOnlyList<LetterOfUndertakingResponse> LettersOfUndertaking,
    string? Version);

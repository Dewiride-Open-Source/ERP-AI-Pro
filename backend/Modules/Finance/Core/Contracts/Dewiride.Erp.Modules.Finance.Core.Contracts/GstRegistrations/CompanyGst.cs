namespace Dewiride.Erp.Modules.Finance.Core.Contracts.GstRegistrations;

// LetterOfUndertaking is the number of the one for the financial year of the date asked for, null while none is entered.
public sealed record CompanyGst(string Gstin, string StateCode, string? LetterOfUndertaking);

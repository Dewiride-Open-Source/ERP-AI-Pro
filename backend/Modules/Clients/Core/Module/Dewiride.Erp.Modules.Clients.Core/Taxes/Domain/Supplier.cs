namespace Dewiride.Erp.Modules.Clients.Core.Taxes.Domain;

// The company as GST sees it on one date. UnionTerritoryTax tells whether a supply within its State carries Union territory tax
// instead of State tax: the CGST Act counts a Union Territory with a Legislature as a State (section 2(103)), and the UTGST Act
// taxes a supply within any other (section 2(114) and (115) of the CGST Act).
internal sealed record Supplier(string StateCode, bool UnionTerritoryTax, bool HasLetterOfUndertaking);

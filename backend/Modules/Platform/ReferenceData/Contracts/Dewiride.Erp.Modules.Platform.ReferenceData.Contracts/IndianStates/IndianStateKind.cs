namespace Dewiride.Erp.Modules.Platform.ReferenceData.Contracts.IndianStates;

// GST counts a Union Territory with a Legislature as a State (CGST Act, section 2(103)): a supply within one carries State tax,
// while a supply within any other Union Territory or within the Other Territory carries Union territory tax (section 2(114) and
// (115)).
public enum IndianStateKind
{
    State = 1,
    UnionTerritory = 2,
    OtherTerritory = 3,
    UnionTerritoryWithLegislature = 4,
}

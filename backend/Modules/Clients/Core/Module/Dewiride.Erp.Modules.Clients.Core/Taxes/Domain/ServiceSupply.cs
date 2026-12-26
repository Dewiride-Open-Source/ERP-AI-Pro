using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;

namespace Dewiride.Erp.Modules.Clients.Core.Taxes.Domain;

// Which GST a supply of services to a client carries.
//
// The place of supply is the State of a registered client, and the State of the address on record of any other in India (IGST Act,
// section 12(2)). In the company's own State the supply is intra-State and carries CGST with SGST or UTGST (section 8(2)), in
// another it is inter-State and carries IGST (section 7(3)). A supply to a unit or developer of a Special Economic Zone is always
// inter-State (section 7(5)(b)) and one to a client outside India has its place of supply abroad (sections 13(2) and 7(5)(a)); both
// are zero-rated: made without IGST under a letter of undertaking, and otherwise with IGST that is claimed back (section 16(1)
// and (3)).
//
// The services whose place of supply follows something else, such as land, an event or a transport (sections 12(3) to (14) and
// 13(3) to (13)), are told apart by the line of an invoice, never by its client.
internal static class ServiceSupply
{
    public static GstCharge ChargeOn(RecipientKind recipient, string? recipientState, Supplier supplier)
    {
        ArgumentNullException.ThrowIfNull(supplier);

        if (IsZeroRated(recipient))
        {
            return supplier.HasLetterOfUndertaking ? GstCharge.ZeroRated : GstCharge.IntegratedTax;
        }

        if (!string.Equals(recipientState, supplier.StateCode, StringComparison.Ordinal))
        {
            return GstCharge.IntegratedTax;
        }

        return supplier.UnionTerritoryTax ? GstCharge.CentralAndUnionTerritoryTax : GstCharge.CentralAndStateTax;
    }

    public static bool IsZeroRated(RecipientKind recipient) => recipient is RecipientKind.SpecialEconomicZone or RecipientKind.Overseas;
}

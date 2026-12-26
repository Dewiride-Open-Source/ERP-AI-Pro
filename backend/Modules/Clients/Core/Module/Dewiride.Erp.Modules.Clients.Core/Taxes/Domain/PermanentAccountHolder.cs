using Dewiride.Erp.BuildingBlocks.Kernel.Taxation;

namespace Dewiride.Erp.Modules.Clients.Core.Taxes.Domain;

// A GSTIN carries the ten characters of its holder's PAN after the State code (CGST Rules, rule 10(1)), and the fourth character of
// a PAN tells what its holder is: P an individual, H a Hindu undivided family (Income Tax Department, FAQs on PAN).
internal static class PermanentAccountHolder
{
    private const int StatusPosition = Gstins.StateCodeLength + 3;

    public static bool IsIndividualOrFamily(string gstin)
    {
        ArgumentNullException.ThrowIfNull(gstin);

        return gstin.Length == Gstins.Length && gstin[StatusPosition] is 'P' or 'H';
    }
}

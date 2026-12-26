using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Persistence.UnitOfWork;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Application;

// Finding something entered already means the page it is entered from is older than the record, which is the same conflict as a
// change made from a version that is not the latest, and the one two people entering it at the same moment get from the database.
internal static class GstRegistrationConflicts
{
    public static readonly Error GstinEntered = Error.Conflict(EfUnitOfWork.ConcurrencyConflictCode, "The company's GST number is entered already; reload and try again.");

    public static readonly Error LetterEntered = Error.Conflict(EfUnitOfWork.ConcurrencyConflictCode, "The letter of undertaking for this financial year is entered already; reload and try again.");
}

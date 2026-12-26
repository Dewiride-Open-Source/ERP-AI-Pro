namespace Dewiride.Erp.Modules.Identity.Users.Contracts.Designations;

// Designations by their id, deleted ones too, because another module's record goes on naming one after its deletion; an id no
// designation ever had is left out, and the answer comes in no particular order.
public interface IDesignations
{
    Task<IReadOnlyList<DesignationEntry>> EntriesOfAsync(IReadOnlyCollection<Guid> designationIds, CancellationToken cancellationToken);
}

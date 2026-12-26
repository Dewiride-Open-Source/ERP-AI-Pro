namespace Dewiride.Erp.Modules.Identity.Users.Contracts.People;

// People by the id of their record, by which another module's records name them. Such a record goes on naming someone who has left, so
// a deactivated or deleted person is answered too, as not active; an id no record ever had is left out, and the answer comes in no
// particular order.
public interface IPeopleRecords
{
    Task<IReadOnlyList<PersonRecord>> RecordsOfAsync(IReadOnlyCollection<Guid> personIds, CancellationToken cancellationToken);
}

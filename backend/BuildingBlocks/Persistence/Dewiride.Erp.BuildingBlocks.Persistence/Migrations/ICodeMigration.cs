using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.BuildingBlocks.Persistence.Migrations;

// A change of the database that needs the program, such as a rule written in C# or the encryption key, and so cannot be written
// as a migration of SQL. The migrator runs it once per database, after every migration of every context and before the seeders,
// and records it in the migrations history of its schema: it is pending until it is complete, and a program that has the schema
// but not the change refuses the database.
public interface ICodeMigration
{
    // Runs in a transaction of its own and answers whether the change is complete; the entry in the history commits with the
    // step that completes it. A step finds by itself what is left to do, because a run that was cut off starts again from the
    // last step that committed, and a transient failure of the database repeats a step after rolling it back.
    Task<bool> StepAsync(DbContext context, CancellationToken cancellationToken);
}

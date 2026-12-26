# ADR-0074: Changes of the database that need the program: code migrations, kept in the migrations history

Status: accepted
Date: 2026-12-26

## Context

- **A migration is SQL.** EF Core turns the operations of a migration, its own and custom ones, into statements and offers no place for work the program does itself; for values calculated from the rows Microsoft names `Sql` ([Managing migrations](https://learn.microsoft.com/ef/core/managing-schemas/migrations/managing#data-operations)). Some changes cannot be written so: a rule that lives in C#, such as Unicode's normal form, for which SQL Server has no function, and everything that needs the encryption key, which never reaches SQL. ADR-0072 therefore had a job of the API fill a column that gets another purpose, and a later release drop the former one: until then every reader has to know both, and the API's database user has no right to drop anything.
- **What says that a change was made.** `deploy.sh` and `rollback.sh` ask a release's migrator for its status before they change anything, and `status`, `migrate` and `retain` stop with exit 4 at a migration in a schema's `__EFMigrationsHistory` that the release does not know (ADR-0053). Every release already published does this. A change kept anywhere else would go unnoticed by them, and an earlier release would read values it cannot understand.
- **EF Core ignores entries of the history it does not know**: applying migrations compares the ids its assembly holds with the ids in the table, so an entry of another kind disturbs neither `MigrateAsync` nor `dotnet ef`.
- **A migration may not use the entities of today**, because it runs against the schema of its own time (the same page of Microsoft's says so). Work that runs after all of them always meets the schema of the program it belongs to.
- **The migrator reads two secrets, its connection strings** (ADR-0050). Work that protects or opens values needs the key as well.

## Decision

- **A code migration is a class that implements `ICodeMigration`** (`BuildingBlocks.Persistence/Migrations`), registered with `services.AddCodeMigration<TMigration>(id, schema)` under an id of the form EF Core gives its migrations and the schema whose context it is handed. The schema may belong to another module or building block, and one class may be registered for several.
- **The migrator runs it once per database**, in `migrate`, after every migration of every context and before the seeders: the contexts in catalogue order, the code migrations of each in the order of their ids. The test databases run them the same way.
- **It works in steps.** `StepAsync` runs in a transaction of its own and answers whether the change is complete. The step that completes it commits the entry in the history of the schema with it, so a run that was cut off goes on after the last step that committed, and the change is pending until all of it is made. Each step takes the lock `code-migrations.<schema>` and asks the history again, so two migrators make each step once.
- **`status` counts a code migration as it counts a migration**: pending until complete, exit 3; unknown to a program that does not have it, exit 4 with its id.
- **What cannot be right is refused**: an id twice in one schema and a schema no context owns before the migrator does anything, an id that a migration of the context has too before the code migration runs.
- **A migrator program names the secrets its code migrations and seeders need** besides the two connection strings: `MigratorApplication.RunAsync(args, hostAssembly, modules, furtherSecrets)`. Every other Key Vault reference still loads empty, and whoever runs the program grants its identity those secrets alone. The Community's migrator names none.

## Options rejected

- **`UseAsyncSeeding`**, the framework's place for data the program calculates: it runs on every `Migrate`, whether anything was applied or not, and leaves no trace an earlier release could stop at. A seeder of the migrator has the same two faults.
- **A custom migration operation**: its generator returns statements, before any row can be read.
- **A migration class that opens a connection of its own**: it would work outside the transaction and the lock of the migration that carries it, and `dotnet ef migrations script` would leave it out without a word.
- **A job of the API**: it has no right to change the schema, both forms stay in use for as long as it runs, and no release knows when it has finished.
- **A table of its own for the history**: releases already published would not look there.

## Consequences

- **A code migration stays in the program for good**, as a migration does: a program that has its schema but not its id refuses every database it ran on. A program without that schema never looks there, so a change that other programs would misread is registered under a schema they all have.
- **A migration never drops what a code migration reads.** A server that skips a release runs all migrations of both releases before any code migration, so the column would be gone before it is read. The code migration drops it itself, in the step that completes it, and the author takes the `DropColumn` out of the migration `dotnet ef` wrote.
- **The former release still runs meanwhile.** A deployment migrates before it replaces the containers, so what the former API writes behind a step stays as it writes it, unless the last step holds the table and looks once more.
- **`scripts/ef/ef.ts update` applies migrations alone**; a developer's database gets the code migrations, like the seeders' rows, from the migrator.
- **A code migration of a module works through the entities**, so its changes are recorded as the system's; SQL of its own is a building block's (`LayerTests`). The first change of a module that needs SQL brings a routine for it to `BuildingBlocks.Persistence`.
- **No module of the Community has one yet.** `TidyNoteNames` of the example tree (ADR-0071) is the example, run and tested with every push.

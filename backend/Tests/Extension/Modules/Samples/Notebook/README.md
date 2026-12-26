# Samples / Notebook

The test module of the program that composes the Community's modules and one more ([Tests/Extension](../../../README.md)). Write down a note and read the notes of everyone. Each of the notes is a record known by its name, which administrators list, open and add.

| Aspect | Value |
|---|---|
| Assembly | `Dewiride.Erp.Extension.Modules.Samples.Notebook` |
| Schema | `samples_notebook` (`NotebookDbContext`): `Notes` (the name, in Unicode's normal form C with one space for any white space and at most 100 characters, indexed for the list; audited) |
| Code migrations | `TidyNoteNames` (`Notes/Persistence/`, `20261226110000_TidyNoteNames`) gives the notes saved before names were tidied that form, each change recorded as the system's; a name that would grow past 100 characters stays as it is ([migrations](../../../../../../docs/guides/migrations.md#a-change-that-needs-the-program)) |
| Route group | `/api/samples/notebook`, each route requiring its permission: `GET /notes` (paged: `page`, `pageSize`, `sort` on `name`, by name by default with the id breaking ties, `filter` on `name` with `eq`, `ne`, `in` and `contains`) and `GET /notes/{id}` (`read`), `POST /notes` (with `Idempotency-Key`, answering 201 with the record's location; `create`) |
| Feature flag | `Erp.Modules.Samples.Notebook` |
| Permissions | `samples.notebook.notes.read` and `samples.notebook.notes.create`, Administrator's alone (declared in `NotebookPermissions`, [ADR-0041](../../../../../../docs/adr/0041-roles-and-permissions.md)); anyone else answers 403 `request.forbidden` |
| Answers | each of the notes is `NoteResponse` (its id and name); an id that no record has answers 404 `note.not-found`, and a name that is missing, blank or longer than 100 characters 400 `request.invalid` keyed `name` |
| Change records | every addition is a row of `audit.ChangeRecords` under the key `samples.notebook.notes` (`RecordChangesAs` in `NoteConfiguration`), written by the persistence building block in the same save ([ADR-0043](../../../../../../docs/adr/0043-change-records-and-the-append-only-audit-schema.md)) |
| Names for the history | `NoteRecordNames` (`Integration/`) implements `IRecordNames` of `BuildingBlocks.Persistence` and names each record by its name, so `Platform/Audit` names them without referencing this module |
| Approval routing | `HumanResourcesRouting` (`Integration/`) replaces who approval requests go to: a step the kind leaves to the asker's manager waits for the HR role, and a request of role steps alone goes where the kind says |
| Contract | `NotebookPermissions` |
| Events | none |

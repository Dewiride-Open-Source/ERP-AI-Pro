# ADR-0075: Files of a record: kept once, reached by the rights its module gives, and filed under it in the history

Status: accepted
Date: 2026-12-26

## Context

- **Files belong to records.** A contract with a client has the agreement both signed, and invoices, bills, expense claims and employees will each have files of their own. `IAttachmentService` (ADR-0022) knew nothing of whom a file belongs to: a module had to keep the ids itself, write its own routes and its own page for them, and check its own permission before each.
- **The general routes cannot serve them.** Every employee holds `platform.attachments.files.read`, so whatever is in the general list is open to all of them, while an agreement with its prices is for finance, managers and administrators.
- **Who may see a file is a question about its record**, and only the module that keeps the record can answer it: whether the record exists, whether it is deleted, and what the caller may do with it.
- **The history files a change under one subject** (ADR-0043), which the entity configuration names by a required foreign key to a recorded type. A file has no such key: its record is a row of another module's schema, and no foreign key crosses schemas. The person and the designation a contract names are rows of another module too, so the history showed their ids.
- **EF Core reads an optional complex value that is missing as the default of its members.** `EntityEntry.Property(…).CurrentValue` answers `0` for the amount of a contract that has none, so the history would record an amount nobody entered. The change tracker's own view, `IUpdateEntry`, answers null for the complex property itself.

## Decision

- **A stored file may belong to one record**, `OwningRecord(Type, Id)`: the change key of the record's type and its id, in two optional columns of `files.Attachments`. A file is given its record when it is uploaded and keeps it.
- **One set of routes serves the files of every record**: `/api/platform/attachments/records/{recordType}/{recordId}/files`, to list, add, link to and delete them, under one permission that every employee holds, `platform.attachments.record-files.use`. That permission opens no record.
- **The module that keeps the record decides.** It registers an `IRecordFiles` for the type and answers what the caller may do with the files of one record: nothing, see them, or change them too. It is handed the caller's permissions as a function, not as a service, because the migrator composes the same modules without the sign-in.
- **Everything that opens nothing answers alike**: a type no module keeps files of, a module that is switched off, a record that does not exist, is deleted or is not the caller's business are the same 404 `attachment.record-not-found`. Somebody who may see the files but not change them gets 403 `request.forbidden`.
- **Files of a record are found through their record alone.** The general list leaves them out, and the general routes that describe, link to or delete one file answer 404 for them. Only the route that follows a download link serves them, by a link the record's own route made.
- **A download link stays what it is** (ADR-0022): bound to the person, valid for minutes, and not checked against the record again while it is.
- **The change of a file is filed under its record**, and under itself when it has none: `FileChangesUnder(recordType, recordId)` names the two columns, and `ReferencesRecordsOf(key)` names the type an id of another module's record points at, so the history shows a name instead of an id.
- **A missing optional value is recorded as missing.** The capture reads `IUpdateEntry`, and a member of a complex value the row is without is null in the record.

## Options rejected

- **Routes in every module that has files**: the same four routes, the streamed upload with its limits, the page and the Server Functions again for each kind of record, and one more place each time where a check can be forgotten.
- **A permission per kind of record on the general routes**: the general module would have to know every other module's records and their rules.
- **An injected `ICallerPermissions` in `IRecordFiles`**: the API alone registers it, so the migrator, which builds the same container to run migrations and seeders, could not compose a module that has files.
- **A table that joins files and records**: a file belongs to one record, so the join would be one row per file with nothing of its own to say.
- **Rights kept with the file**: they would be a copy that is wrong from the moment a role or the record changes.
- **Asking for the rights again when a link is opened**: the browser follows the link as an ordinary request within minutes of asking for it, and the session and the permission are still checked.
- **Recording the members of a missing value as their defaults and telling readers to ignore them**: the history would state amounts that nobody ever entered.

## Consequences

- **A new kind of record gets files with one class** in its module's `Integration/` and the web components `ChosenFiles` and `RecordFiles`; `ChangeRecordRules` checks that each type is a recorded one, kept by its own module and by one class only.
- **`IAttachmentService` asks for the record** in `ListAsync`, `DeleteAsync` and `CreateDownloadLinkAsync`, null for a file without one, and answers `attachment.not-found` for a file of any other record. `GetAsync` and `OpenAsync` take any file, for the ERP's own use.
- **Files of a deleted record stay stored** and nobody reaches them; removing their content belongs to the documents phase, as for every deleted file.
- **There is no limit on the number of files of a record**; the list is paged like every other.
- **A module's flag now closes its records' files too**, although the routes belong to `Platform/Attachments`, whose own flag closes the files of every record.
- **Every record kept of an amount or another optional value that was not there says null**, before and after.

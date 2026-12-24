# Platform / Email

HTTP surface of the email building block (`BuildingBlocks/Email`, `IEmailLog` and `IEmails`): say how the ERP sends its emails, list every email with where it stands, send the caller a test email and send an email again ([ADR-0070](../../../../docs/adr/0070-emails-queued-in-the-senders-transaction-sent-by-one-job-through-microsoft-graph-from-one-shared-mailbox.md), [Emails](../../../../docs/architecture/email.md)). The queue, the job that sends, the template, the transports and the table live in the building block, so that a module sends an email without referencing this module and emails go out whatever this module's flag says; this module adds the routes and the handlers.

| Aspect | Value |
|---|---|
| Assembly | `Dewiride.Erp.Modules.Platform.Email` |
| Schema | none of its own; the building block owns `platform_email` (`EmailDbContext`: `EmailMessages`) |
| Route group | `/api/platform/email`: `GET /delivery`, `GET /messages` (paged: `page`, `pageSize`, `sort` on `queuedAt` and `sentAt`, newest first by `queuedAt` by default with the id breaking ties, `filter` on `sent` with `eq`, `ne` and `in`, on `queuedAt` also with `gt`, `gte`, `lt` and `lte`, and on `text` with `contains`, which searches the subject and the recipients' names and addresses), `POST /messages/tests` (idempotency key), `POST /messages/{id}/send-again` |
| Feature flag | `Erp.Modules.Platform.Email`; it gates the routes only, and the ERP sends its emails while it is off |
| Permissions | `platform.email.messages.read` (both `GET` routes) and `platform.email.messages.send` (both `POST` routes), Administrator's alone (declared in `EmailPermissions`, [ADR-0041](../../../../docs/adr/0041-roles-and-permissions.md)); anyone else answers 403 `request.forbidden` |
| Answers | the delivery is `EmailDeliveryResponse` (`none`, `folder` or `microsoft365`, the sender's address and name, and the folder that receives the files); an email is `EmailResponse` (kind, recipients, subject, the number of files attached, when it was queued, the state `waiting`, `sent` or `failed`, when it was sent, when the next try is, and the code and message of the reason the latest try failed). The text of an email is never answered |
| Test email | goes to the work email of the caller's own record (`IPeopleContacts` of `Identity.Users.Contracts`) through the queue and the job every email takes, under the kind `platform.email.test`; 422 `email.not-set-up` while the ERP is not set up to send emails and 422 `email.recipient-invalid` for a caller without a record or whose address is not one |
| Send again | puts the run that sends the email back as due at once, so the email keeps its place; for an email that could not be sent, or one that waits for its next try. An unknown id answers 404 `email.not-found`, and an email that was sent, or that no run carries yet, 409 `email.not-resendable`. Any other answers 422 `email.not-set-up` while the ERP is not set up to send emails, and otherwise 409 `email.not-resendable` while it waits for its first try or is being tried |
| Contract | `EmailPermissions` |
| Events | none |

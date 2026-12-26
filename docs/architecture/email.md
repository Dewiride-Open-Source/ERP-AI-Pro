# Emails

In one paragraph: a module describes an email (whom it goes to, its subject and its content in blocks) and queues it last in the command that makes the change it tells about, so the email is saved with the change or not at all; after the commit the job `platform.email.send` sends it, tries again for about six hours while the mail service cannot take it, and gives up with a reason otherwise; the ERP sends through Microsoft Graph from one shared mailbox, in local development as in production; administrators see every email, without its text, on `/platform/email`, where they send themselves a test and send again an email that could not be sent ([ADR-0070](../adr/0070-emails-queued-in-the-senders-transaction-sent-by-one-job-through-microsoft-graph-from-one-shared-mailbox.md)). The mailbox, the right to send from it, the domain's records and what to do when an email does not arrive are in the [email runbook](../operations/runbooks/email.md).

| Part | Where | What it does |
|---|---|---|
| Building block | `backend/BuildingBlocks/Email` (`AddErpEmail()`, called by `AddErpPlatform` after `AddErpIntegrationEvents()` for every host) | `IEmails` (queue an email), `IEmailLog` (the list, how emails are delivered, sending again), the content blocks and the template, the relay, the job, the retention, the port `IEmailTransport`, `EmailDbContext` (schema `platform_email`, one table, `EmailMessages`) |
| Graph transport | `backend/BuildingBlocks/Authentication`, `Graph/GraphEmailTransport`, registered in the API alone | sends one email through Microsoft Graph with the application's token |
| Module | `backend/Modules/Platform/Email` (schema `null`, flag `Erp.Modules.Platform.Email`) | the four routes under `/api/platform/email` and their handlers |
| Consumers | `backend/BuildingBlocks/Approvals`, `Reminding/`; `backend/Modules/Clients/Core`, `Engagements/Application/Reminding/` | the notice of a step that starts to wait and the morning's reminder ([approvals](approvals.md), section "Emails to approvers"); the reminder of a contract that ends ([Clients](../../backend/Modules/Clients/Core/README.md#contracts-with-a-client)) |
| Web | `frontend/apps/web/src/features/platform/email`, route `/platform/email` | how emails are sent, the list, the test email, sending again |

A consumer references `BuildingBlocks.Email` alone, never `Platform/Email`.

## Sending an email

The module's context maps the lent table, left out of its migrations by its configuration:

```csharp
public DbSet<EmailMessage> EmailMessages => Set<EmailMessage>();
```

and the command that makes the change queues the email last, after its own checks:

```csharp
var queued = await emails.QueueAsync(
    context,
    new EmailDraft(
        "finance.sales.invoice-issued",                 // three lower-case kebab segments, the module's permission prefix first
        $"{invoice.Id.Value:D}",                        // the occasion, built from ids and dates
        [new EmailRecipient(client.Name, client.Email)],
        $"Invoice {invoice.Number}",
        new EmailContent("Invoices", "Your invoice", [new EmailFacts(facts), new EmailButton("Open the invoice", $"/finance/sales/invoices/{invoice.Id.Value:D}")]))
    {
        Attachments = [invoice.PdfId],
    },
    cancellationToken);
```

- **With a context** the call must run inside the unit of work's transaction and on a context that maps the table; it throws otherwise. The email is then saved with the change. **Without one** it is saved at once, for a caller that saves no change of its own, such as a job.
- **One kind and key is one email.** Asking again for the same occasion answers the id of the email already queued, so a job that runs twice writes to nobody twice, as long as the email is kept (section "Where an email stands"). Two callers at the same moment leave one email.
- **What a draft may hold**: 1 to 50 recipients, each with an address that parses as exactly one address of at most 254 characters (422 `email.recipient-invalid`); files by their `AttachmentId`, at most 3,000,000 bytes together (`email.attachments-too-large`, `email.attachment-missing`); a subject, whose line breaks become spaces and which is cut at 255 characters. A malformed kind, key or an empty content is a mistake of the caller and throws.
- **While the ERP is not set up to send emails** the call answers 422 `email.not-set-up`. A command whose change matters without the email asks `IEmails.IsSetUp` first, or passes over that answer.
- Everyone an email goes to sees the others' addresses. Where they should not, queue one email per person, as the approvals do.

## Content and look

A module never writes HTML. `EmailContent` is the area of the ERP the email comes from, by the name the menu gives it, a heading and blocks: `EmailParagraph`, `EmailFacts` (labels with their values), `EmailList` (items with a detail and a link), `EmailButton` and `EmailNote`. `EmailTemplate` renders them in one look:

- Every value is encoded, and a link is built only from a path of the ERP (`/platform/approvals`) on `Erp:Platform:Identity:WebOrigin`; a path that could lead to another site throws.
- The layout is tables with a style on every element, one column at most 600 pixels wide, because mail programs differ in what they keep of a message. The style block, which some drop, only narrows the margins on a phone. Classic Outlook lays a message out with Word, which knows no maximum width and no padding on a link ([what Word reads](https://learn.microsoft.com/previous-versions/office/developer/office-2007/aa338201%28v=office.12%29)) and falls back to a font of its own ([rendering issues](https://learn.microsoft.com/troubleshoot/dynamics-365/customer-insights/journeys/email/email-troubleshoot-rendering)), so conditional comments give it a table of fixed width, a button whose cell is padded and Segoe UI.
- An email brings one palette, a light one, and no rule for dark mode. A mail program in dark mode changes a message's colours itself: Outlook turns the lightness of each around and keeps its tint ([Microsoft's code](https://github.com/microsoft/roosterjs/blob/master/packages/roosterjs-color-utils/lib/utils/getDarkColor.ts)), so a light page comes out dark and dark words light. Outlook for Mac makes the same mid-grey of every tinted background, light or dark, so text stands on the page or on the brand's colour alone, and an email and the details in it are outlined, not filled. `EmailPaletteTests` recolour the palette as Outlook on the web and Outlook for Mac do and hold every pair of text and background at a contrast of at least 4.5 to 1 there and as written. No colour is pure black or white, which mail programs invert first ([light and dark modes](https://learn.microsoft.com/dynamics365/customer-insights/journeys/email-dark-mode)), and a border is a cell of the line's colour around one of the page's, because a border of its own keeps its light colour in the dark.
- The inbox shows the start of a message beside its subject, so a hidden first line holds what the first block says: its text, the values of its facts or the items of its list.
- The head shows the sender's name, `Erp:Platform:Email:SenderName`, with its first letter as a mark, and the area above the heading. The foot says who sent it and that replies are not read.

## From the queue to the mail service

1. The commit announces the email, and `EmailRelay`, a run source of the job runner ([background jobs](background-jobs.md)), hands it to the job `platform.email.send` under the key `email:<id>` and notes the run's id on the row. A full pass at the first poll after a start and once an hour finds an email whose process stopped before the announcement, and asking again for the same occasion announces its email too.
2. The job reads the email, opens its files and gives them to the transport that `Erp:Platform:Email:Delivery` names. The transport's answer decides: taken; `Unavailable`, tried again, 12 times in all, after one minute doubling to one hour; or any other failure, which is final.
3. Once taken, the row keeps the time and loses its text. A process that stops between the service's answer and that record sends the email again, so an email is sent at least once.

| Delivery | Transport | Where it is allowed |
|---|---|---|
| `none` | none; `QueueAsync` refuses | everywhere; the default, and what the local containers and `dotnet ef` run with |
| `microsoft365` | `GraphEmailTransport`: `POST /users/{SenderAddress}/sendMail` with the application's token, the text as HTML, the files inline, `saveToSentItems` false, so the mailbox keeps no copy of a text the ERP deletes | everywhere, `local-dev` included; the API alone holds the sign-in it needs |

How Graph's answers are read:

| Answer | Reason the page shows | Tried again |
|---|---|---|
| 2xx | sent | |
| unreachable, 408, 429, 5xx | `email.service-unavailable` | yes |
| no token, 401, 403 | `email.sender-refused`: Microsoft 365 does not let the ERP send from its address | yes, because a new right to send takes up to two hours to arrive |
| 404 | `email.sender-unknown`: no mailbox has the ERP's address | yes |
| 413 | `email.too-large` | no |
| anything else | `email.rejected`: one of the addresses may be wrong | no |

The Graph client of the emails has a pipeline of its own with a limit of 90 seconds a request, because up to 4 MB travel in one (`HttpClientResilience.AllowRequestsUpTo`), and never repeats a request by itself.

## Where an email stands

Nothing about it is stored. An email with a time of sending is sent; any other is read from its job run: waiting while the run is not finished, with the time of the next try and the reason of the last one, or not sent once the run gave up, was cancelled on the jobs page or is gone. Sending again (`IEmailLog.SendAgainAsync`) puts that same run back as due at once, and answers 422 `email.not-set-up` while `Delivery` is `none`, because the run could only be given up again.

The row lives as long as a finished job run (`Erp:Platform:Jobs:FinishedRunRetention`, 400 days, counted from when it was queued): `EmailRetentionSweep` deletes it in the migrator's `migrate` and `retain` alone. `EmailMessage` is neither audited nor append-only, because the relay and the job mark it; what caused an email is recorded with the change that asked for it.

## The page and who sees what

`/platform/email` is the administrators' alone (`platform.email.messages.read` and `.send`). It says how and from which address the ERP sends, lists every email with its recipients, subject, times and state, newest first, searchable by subject, name and address, and never shows what an email says. It cannot hear an email go, so after a test email or another try it reads itself again 2, 5 and 12 seconds later, whether or not the reading before succeeded, and skips a reading while the browser has no network. When a try of an email has ended, a status message says how to a person who does not see the list, and when a reading takes away the button or the row that held the focus, the focus moves to the email's subject, or to the heading "All emails" once the email has left the list. The test email goes to the work email of the caller's own record and takes the way every email takes. With the module's flag off the ERP still sends its emails.

## Tests

| Where | What |
|---|---|
| `Tests/BuildingBlocks/…UnitTests/Email` | addresses, keys, kinds, subjects and drafts; the settings and their check; the palette's contrast, as written and as Outlook recolours it in dark mode; the template (encoding, links, the inbox line, HTML every mail program can read); the job's outcomes |
| `Tests/BuildingBlocks/…UnitTests/Authentication/Graph` | the request Graph receives and how each of its answers is read |
| `Tests/BuildingBlocks/…IntegrationTests/Email` | an email that commits or rolls back with its change, one kind and key asked for at once, the relay's passes, attempts through the real job, the list and the states, the retention |
| `Modules/Platform/Email/Tests` | the handlers (unit); every route's permission, the feature gate, the list, the test email and sending again (integration) |
| `Tests/Host/…/Email` and `…/Configuration` | an email from the queue to the test mailbox through the API's own registrations; a start with a missing or malformed setting, which fails naming it |
| `Tests/Architecture` | `LentTableTests`: every context maps the table as its owner keeps it |
| `frontend/e2e/tests/platform/email` | the page on every project in light and dark |

No test reaches Microsoft: `TestMailbox` of the testing library answers the Graph transport, keeps what was sent and refuses an address when a test says so, and `EmailDriver` sends one email in a host whose job loop does not run. The end-to-end host queues an email at `POST /api/__test/email/messages` and delivers what is due to an address at `POST /api/__test/email/deliveries` ([testing](../guides/testing.md)).

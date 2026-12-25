# Architecture overview

ERP-AI-Pro is a modular monolith: one ASP.NET Core process hosts independent business modules behind one Next.js web application, deployed with Docker Compose on an on-premises Ubuntu server.

This repository is the Community edition, licensed LGPL-3.0-only. Anybody who hosts it can compose modules of their own beside the Community's without changing it ([composing more modules](composing-more-modules.md)). The Enterprise edition has its own hosts in the private repository `Dewiride-Enterprise/ERP-AI-Pro-Enterprise`, which compose the Community modules and additional proprietary modules through the Community host entry points; Enterprise depends on Community, never the reverse ([ADR-0030](../adr/0030-community-and-enterprise-editions.md), [dependency rules](dependency-rules.md#editions)).

```
┌──────────────┐   https    ┌─────────────┐   /api/*   ┌──────────────────────────────────┐
│   Browser    │ ─────────▶ │ Edge proxy  │ ─────────▶ │ Dewiride.Erp.Host.Api             │
│ (cookie only)│            │ TLS, limits │            │  BuildingBlocks + Modules         │
└──────────────┘            │             │   /*       │  Entra ID OIDC (BFF)              │
                            │             │ ─────────▶ │  EF Core → SQL Server / Azure SQL │
                            └─────────────┘            └──────────────────────────────────┘
                                   │                              │
                                   ▼                              ▼
                            ┌─────────────┐            Azure App Configuration + Key Vault
                            │ Next.js web │            (labels local-dev / production)
                            │ standalone  │            Azure Blob Storage: attachments,
                            └─────────────┘            Entra only, encrypted by the API
```

## Runtime pieces

| Piece | Technology | Notes |
|---|---|---|
| API host | .NET 11, ASP.NET Core minimal APIs | composes every module of `Modules.All` with `AddErpApi` and `UseErpApi` of `Hosts/Composition`; owns authentication, authorization, antiforgery, rate limiting, ProblemDetails, OpenAPI, health |
| Modules | one assembly + one contracts assembly each | own schema, route group, feature flag, permissions; communicate through contracts and integration events |
| Web app | Next.js 16 App Router | routing-only `app/`, feature folders mirroring modules, Server Components and Server Functions, nonce CSP |
| Database | SQL Server (owner's instance) / Azure SQL | one database, schema per module, migrations per module, applied by the migrator container in production |
| Attachments | Azure Blob Storage (Azurite in tests, CI and the local containers) | `BuildingBlocks.Attachments` behind `IAttachmentService`: files encrypted by the API with an AES-256-GCM envelope, each file's data key wrapped by a key-encryption key kept as a Key Vault secret, before they reach one Entra-only storage account per environment, metadata in the `files` schema, routes in the `Platform/Attachments` module ([attachments](attachments.md), ADR-0022) |
| Background jobs | SQL schema `platform_jobs`, a runner hosted by the API | `BuildingBlocks.Jobs`: runs queued under idempotency keys, claimed under leases by the runner the API alone hosts, run as the system actor, retried with doubling delays and then dead-lettered, recurring schedules in India time (the nightly account check is the first), finished runs deleted by the migrator after 400 days; routes and pages in the `Platform/Jobs` module ([background jobs](background-jobs.md), [ADR-0059](../adr/0059-background-jobs-a-persistent-queue-leases-ist-schedules-and-the-nightly-account-check.md)) |
| Integration events | an `OutboxMessages` table in each publishing module's schema and a `ProcessedMessages` table in each subscribing module's, relayed by the API's job runner | `BuildingBlocks.IntegrationEvents`: an event published inside a command's unit of work is written to the module's own outbox in that transaction; once it committed, the runner's poll passes it on as one background-job run per subscriber, which handles it as the system actor in its own module's transaction together with its processed record; at least once, in no particular order; passed-on events deleted by the migrator after 400 days ([integration events](integration-events.md), [ADR-0060](../adr/0060-integration-events-per-module-outboxes-deliveries-as-job-runs-and-no-order.md)) |
| Document numbering | SQL schema `platform_numbering` | `BuildingBlocks.Numbering`: a numbering per kind of document a module declares, set up by Finance or an administrator on `/platform/numbering`; the command that issues a document takes its number in its own transaction under a lock of that kind, so a year's numbers run without a gap; a year's format is fixed once it gives a number, and the rule of the CGST Rules its numbers follow is the statutory parameter set `gst.document-serial-numbers` ([document numbering](document-numbering.md)) |
| Approvals | SQL schema `platform_approvals` | `BuildingBlocks.Approvals`: a module declares each kind of approval it needs and submits a request in the command that changes its record; each step waits for the asker's manager or a role on `/platform/approvals`, and a decision moves the record in the same transaction on the module's context through the module's outcome handler; the people a step waits for are emailed at once and again when it is due ([approvals](approvals.md)) |
| Emails | SQL schema `platform_email`, Microsoft Graph | `BuildingBlocks.Email`: a module queues an email in the transaction of the change it tells about, and a background job sends it, trying again for about six hours, from one shared mailbox through Microsoft Graph with the API's own certificate; administrators see each email without its text, and send one again, on `/platform/email` in the `Platform/Email` module ([emails](email.md), [ADR-0070](../adr/0070-emails-queued-in-the-senders-transaction-sent-by-one-job-through-microsoft-graph-from-one-shared-mailbox.md)) |
| Field protection | AES-256-GCM, a key per environment in Key Vault | `BuildingBlocks.Encryption`: PAN, Aadhaar and bank account numbers are encrypted by the ERP before they are saved, each column under a purpose of its own, and are withheld from the change history and the stored replies ([field protection](field-protection.md)) |
| Audit trail | SQL schema `audit` | the security events of sign-in ([ADR-0038](../adr/0038-sign-in-limit-security-events-and-the-audit-schema.md)) and a change record of every change to an auditable record, written in the same save with who, when, from where and the values before and after, which the running API may only insert and the migrator alone deletes past their retention; read by administrators through the `Platform/Audit` module ([ADR-0043](../adr/0043-change-records-and-the-append-only-audit-schema.md)) |
| Configuration | Azure App Configuration + Key Vault | one store, environment labels, secrets as Key Vault references |
| Identity | Microsoft Entra ID | BFF cookie session issued by the API to a person whose record the module `Identity/Users` admits ([ADR-0039](../adr/0039-people-and-their-admission.md)); every route that is not anonymous requires a permission, except the few any signed-in person may use, held through the person's app roles and the roles assigned to their record ([ADR-0041](../adr/0041-roles-and-permissions.md)) |
| Observability | OpenTelemetry | OTLP exporter when configured; Aspire dashboard locally |
| AI | Microsoft.Extensions.AI | the Community AI foundation: one `IChatClient` pipeline, the prompt library and tool registry, evaluation and safety; AI features are Enterprise modules, every capability behind a feature flag ([AI capabilities](ai-capabilities.md)) |

## Request flow

1. The browser calls the web origin. Static assets and pages are served by Next.js; `/api/*` is routed to the API (the `proxy.ts` runtime rewrite, or the edge proxy in production).
2. The API validates the authentication cookie, the caller's permission and, on state changes, the antiforgery token, then dispatches to the module endpoint group.
3. Module endpoints bind the request, call a command or query handler, and map the `Result` to a typed HTTP result. Handlers use the module's DbContext; cross-module data comes from contracts.
4. Domain events raised inside the transaction are handled inside it; a handler of the module's `Integration/Publishers` turns one into an integration event, a row of the module's own outbox saved in the same transaction. After the commit the API's job runner passes each event on in-process, as one background-job run per subscriber, each run handling it in the subscriber's module's own transaction ([integration events](integration-events.md)).
5. Files stream through the API in both directions; the browser never talks to storage. An upload is checked (name, type, content and size), hashed, encrypted and staged in Blob Storage, committed unless identical stored content can be verified to open, and recorded; a download is a short-lived link bound to the person who asked for it, then a decrypted stream whose redemption is recorded ([attachments](attachments.md)).

## Repository layout

See the repository README for the top-level map and `module-anatomy.md` for the inside of a module.

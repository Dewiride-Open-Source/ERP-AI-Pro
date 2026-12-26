# Documentation index

| Section | Contents |
|---|---|
| [Roadmap](roadmap/ROADMAP.md) | generated view of `roadmap/roadmap.json`, the single source of truth for what is planned, in progress and done |
| [Architecture](architecture/overview.md) | [overview](architecture/overview.md), [module anatomy](architecture/module-anatomy.md), [dependency rules](architecture/dependency-rules.md), [naming and namespaces](architecture/naming-and-namespaces.md), [adding a module](architecture/adding-a-module.md), [composing more modules](architecture/composing-more-modules.md), [persistence](architecture/persistence.md), [application pipeline](architecture/application-pipeline.md), [HTTP conventions](architecture/http-conventions.md), [request pipeline](architecture/request-pipeline.md), [attachments](architecture/attachments.md), [background jobs](architecture/background-jobs.md), [document numbering](architecture/document-numbering.md), [approvals](architecture/approvals.md), [emails](architecture/email.md), [field protection](architecture/field-protection.md), [design system](architecture/design-system.md), [AI capabilities](architecture/ai-capabilities.md) |
| [Guides](guides/local-development.md) | [local development](guides/local-development.md), [testing](guides/testing.md), [adding a setting, flag or secret](guides/adding-a-setting.md), [comment policy](guides/comment-policy.md), [observability](guides/observability.md), [migrations and seeding](guides/migrations.md) |
| [Security](security/auth-threat-model.md) | [authentication threat model](security/auth-threat-model.md): cross-site request forgery, session fixation, open redirects, token leakage, token replay, the front-channel sign-out, the sign-in limit, the audit trail and the residual risks |
| [Operations](operations/github-repository-settings.md) | [GitHub repository settings](operations/github-repository-settings.md), [Azure bootstrap](operations/azure-bootstrap.md), [secrets runbook](operations/runbooks/secrets.md), [migrations runbook](operations/runbooks/migrations.md), [deploy runbook](operations/runbooks/deploy.md) (cutting a release, deploying it with `deploy.sh`, rolling back, when a rollout fails), [proxy runbook](operations/runbooks/proxy.md) (the address, the proxy's volume and the root certificate devices trust), [host setup runbook](operations/runbooks/host-setup.md) (the bootstrap of the production server, the client certificates, `.env`, the root certificate on each device, upkeep), [database runbook](operations/runbooks/database.md) (the production database: setup, the first migration, size, tiers, restore), [home address runbook](operations/runbooks/home-address.md) (the rules that admit the home's public address to the production database and the production and backup storage accounts, and moving them when the address changes), [restore runbook](operations/runbooks/restore.md) (what protects each part, restoring the database, an attachment, the server's own files and a rebuilt server, and the rehearsal with its record), [go-live checklist](operations/runbooks/go-live.md) (the steps that put the ERP into use on the production server, each with its check, and its record), [records runbook](operations/runbooks/records.md) (each record the law asks the company to keep, where it lives, for how long, and handing a time range over), [email runbook](operations/runbooks/email.md) (the mailbox the ERP sends from, its right to send, the domain's records, turning the emails on, and what to do when one does not arrive) |
| [Contributor licence agreements](cla/sign-cla.md) | how outside contributors sign, and the [individual](cla/individual-cla-1.0.md) and [corporate](cla/corporate-cla-1.0.md) agreements |
| [Configuration register](configuration.md) | every configuration key, feature flag and secret name |
| [Routing register](routing.md) | every API route group and web route |
| [OpenAPI document](openapi/erp.json) | the committed contract of the API, refreshed by `OpenApiSnapshotTests` and the source of the generated web client |

## Architecture decision records

| ADR | Title |
|---|---|
| [0001](adr/0001-record-architecture-decisions.md) | Record architecture decisions |
| [0002](adr/0002-modular-monolith-module-anatomy.md) | Modular monolith with four projects per module |
| [0003](adr/0003-dotnet-10-slnx-cpm-lock-files.md) | .NET 10 LTS, XML solution format, central package management and host lock files |
| [0004](adr/0004-bff-cookie-auth-entra-id.md) | Backend-for-frontend cookie authentication with Microsoft Entra ID |
| [0005](adr/0005-configuration-and-secrets.md) | Configuration and secrets model |
| [0006](adr/0006-testing-platform-xunit-v3.md) | Microsoft.Testing.Platform with xUnit v3 |
| [0007](adr/0007-nextjs-app-router-feature-folders.md) | Next.js App Router with feature folders that mirror the backend |
| [0008](adr/0008-local-sql-server-and-azure-sql.md) | Owner's SQL Server for development, Azure SQL in production, one schema per module |
| [0009](adr/0009-third-party-packages.md) | Third-party package approvals and bans |
| [0010](adr/0010-azure-provisioning-tier-and-credential-model.md) | Azure provisioning, App Configuration tier and operational credential model |
| [0011](adr/0011-configuration-source-selection-and-runtime-credential.md) | Configuration source selection and runtime credential |
| [0012](adr/0012-feature-flag-catalog-and-defaults.md) | Feature flag catalog, default-enabled modules and the disabled-module contract |
| [0013](adr/0013-persistence-conventions-and-test-databases.md) | Persistence conventions, per-process test databases and the CI SQL Server action |
| [0014](adr/0014-cn-class-name-helper.md) | The `cn` package replaces `clsx` and `tailwind-merge` |
| [0015](adr/0015-auditing-soft-delete-and-domain-primitives.md) | Auditing, soft delete, row versions, the actor model and the domain primitives |
| [0016](adr/0016-application-pipeline-and-idempotency.md) | The application pipeline, the unit of work, query contracts and idempotency keys |
| [0017](adr/0017-http-conventions-openapi-snapshot-and-generated-client.md) | HTTP conventions, the committed OpenAPI document and the generated TypeScript client |
| [0018](adr/0018-transport-security-and-the-request-pipeline-order.md) | Transport security and the request pipeline order |
| [0019](adr/0019-rate-limiting-reference-data-caching-and-health.md) | Rate limiting, reference-data caching and health checks |
| [0020](adr/0020-observability-baseline.md) | Observability baseline |
| [0021](adr/0021-migrator-program-and-seeding.md) | The migrator program, migration tooling and seeding |
| [0022](adr/0022-attachments-in-azure-blob-storage.md) | Attachments in Azure Blob Storage behind an application encryption envelope |
| [0023](adr/0023-design-tokens-shared-theme-and-generated-primitives.md) | Design tokens, the shared theme stylesheet and generated primitives |
| [0024](adr/0024-frontend-structure-and-import-boundaries.md) | Frontend structure and import boundaries |
| [0025](adr/0025-forms-typed-submissions-and-form-composites.md) | Forms: typed submissions, one schema, field-error mapping and the form composites |
| [0026](adr/0026-server-driven-lists-and-the-data-table.md) | Server-driven lists: the view in the address and the data table |
| [0027](adr/0027-feedback-motion-and-the-accessibility-baseline.md) | Feedback, motion and the accessibility baseline |
| [0028](adr/0028-playwright-matrix-navigation-crawl-and-sharded-reports.md) | Playwright matrix, navigation crawl and sharded reports |
| [0029](adr/0029-captures-of-a-page-at-rest-and-the-hydration-marker.md) | Captures of a page at rest and the hydration marker |
| [0030](adr/0030-community-and-enterprise-editions.md) | Community and Enterprise editions, the LGPL-3.0-only licence and the contributor licence agreement |
| [0031](adr/0031-sign-in-through-entra-in-the-api.md) | Sign-in through Microsoft Entra ID in the API |
| [0032](adr/0032-token-cache-in-sql-server-and-the-data-protection-key-ring.md) | The token cache in SQL Server and the Data Protection key ring |
| [0033](adr/0033-antiforgery-for-requests-the-session-cookie-signs-in.md) | Antiforgery for requests the session cookie signs in |
| [0034](adr/0034-session-endpoints-bearer-tokens-per-route-and-the-security-description.md) | Session endpoints, bearer tokens per route and the security description |
| [0035](adr/0035-signed-in-browser-tests-through-an-end-to-end-api-host.md) | Signed-in browser tests through an end-to-end API host |
| [0036](adr/0036-web-sign-in-the-session-in-the-browser-and-single-sign-out.md) | Web sign-in, the session in the browser and single sign-out |
| [0037](adr/0037-the-authenticated-application-shell.md) | The authenticated application shell |
| [0038](adr/0038-sign-in-limit-security-events-and-the-audit-schema.md) | The sign-in limit, security events and the audit schema |
| [0039](adr/0039-people-and-their-admission.md) | People and their admission |
| [0040](adr/0040-directory-invitations.md) | Directory invitations |
| [0041](adr/0041-roles-and-permissions.md) | Roles and permissions |
| [0042](adr/0042-departments-designations-and-positions.md) | Departments, designations and positions |
| [0043](adr/0043-change-records-and-the-append-only-audit-schema.md) | Change records and the append-only audit schema |
| [0044](adr/0044-npm-advisory-gate-and-eslint-10.md) | The npm advisory gate and ESLint 10 through @eslint/compat |
| [0045](adr/0045-people-pages-and-the-permission-catalogue.md) | People pages and the permission catalogue |
| [0046](adr/0046-organisation-pages-my-profile-and-the-saved-theme.md) | Organisation pages, My profile and the saved theme |
| [0047](adr/0047-user-lifecycle-the-account-check-and-the-team-handover.md) | User lifecycle: the account check, the team handover and two administrators at once |
| [0048](adr/0048-the-edge-proxy-caddy-on-the-servers-local-address.md) | The edge proxy: Caddy on the server's local address |
| [0049](adr/0049-the-production-host-a-deploy-account-keys-from-the-home-network-and-nightly-updates.md) | The production host: a deploy account, keys from the home network, nightly updates |
| [0050](adr/0050-the-production-database-azure-sql-basic-with-microsoft-entra-only-users.md) | The production database: Azure SQL Basic with Microsoft Entra-only users |
| [0051](adr/0051-the-production-attachments-storage-geo-redundant-and-reachable-from-the-homes-address-alone.md) | The production attachments storage: geo-redundant, reachable from the home's address alone |
| [0052](adr/0052-the-edge-proxys-tls-policy-limits-timeouts-headers-and-access-log.md) | The edge proxy's TLS policy, limits, timeouts, headers and access log |
| [0053](adr/0053-the-release-public-images-a-dependabot-gate-attestations-verified-on-the-server-and-the-deployment-scripts.md) | The release: public images, a Dependabot gate, attestations verified on the server, and the deployment scripts |
| [0054](adr/0054-failed-sql-spans-rely-on-the-sqlclient-instrumentation.md) | Failed SQL spans rely on the SqlClient instrumentation to keep SQL Server's message out |
| [0055](adr/0055-the-production-host-restarts-an-unhealthy-container-and-alerts-nobody.md) | The production host restarts an unhealthy container and alerts nobody |
| [0056](adr/0056-the-servers-own-files-backed-up-nightly-sealed-to-an-operator-key-and-the-restore-drill.md) | The server's own files backed up nightly, sealed to an operator key, and the restore drill |
| [0057](adr/0057-the-production-topology.md) | The production topology |
| [0058](adr/0058-records-kept-a-year-inside-india.md) | Records kept a year inside India |
| [0059](adr/0059-background-jobs-a-persistent-queue-leases-ist-schedules-and-the-nightly-account-check.md) | Background jobs: a persistent queue, leases, IST schedules and the nightly account check |
| [0060](adr/0060-integration-events-per-module-outboxes-deliveries-as-job-runs-and-no-order.md) | Integration events: per-module outboxes, deliveries as job runs, and no order |
| [0061](adr/0061-a-module-scaffolder-that-registers-what-it-writes-proven-on-every-push.md) | A module scaffolder that registers what it writes, proven on every push |
| [0062](adr/0062-reference-data-seeded-lists-every-iso-currency-dated-exchange-rates-and-financial-periods.md) | Reference data: seeded lists, every ISO currency, dated exchange rates and financial periods |
| [0063](adr/0063-statutory-parameters-dated-rows-in-versioned-sets-typed-reads-by-date-and-the-first-gst-datasets.md) | Statutory parameters: dated rows in versioned sets, typed reads by date and the first GST datasets |
| [0064](adr/0064-statutory-datasets-tds-under-the-income-tax-act-2025-company-tax-and-depreciation.md) | Statutory datasets: TDS under the Income-tax Act, 2025, company tax and depreciation |
| [0065](adr/0065-statutory-datasets-labour-provident-fund-esi-gratuity-bonus-professional-tax-and-welfare-funds.md) | Statutory datasets: provident fund, ESI, gratuity, bonus, professional tax and labour welfare funds |
| [0066](adr/0066-document-numbering-series-per-kind-of-document-fixed-for-a-year-at-its-first-number-and-taken-in-the-issuing-transaction.md) | Document numbering: a series per kind of document, fixed for a year at its first number and taken in the issuing transaction |
| [0067](adr/0067-opentelemetry-1-21-brings-system-diagnostics-diagnosticsource-11-to-the-net-10-hosts.md) | OpenTelemetry .NET 1.21 brings System.Diagnostics.DiagnosticSource 11 to the .NET 10 hosts |
| [0068](adr/0068-approvals-requests-in-the-asking-modules-transaction-ordered-steps-by-manager-or-role-decided-with-the-modules-outcome-and-one-inbox.md) | Approvals: requests in the asking module's transaction, ordered steps by manager or role, decided with the module's outcome, and one inbox |
| [0069](adr/0069-net-11-for-the-backend-and-node-26-for-the-web.md) | .NET 11 for the backend and Node 26 for the web |
| [0070](adr/0070-emails-queued-in-the-senders-transaction-sent-by-one-job-through-microsoft-graph-from-one-shared-mailbox.md) | Emails: queued in the sender's transaction, sent by one job, through Microsoft Graph from one shared mailbox |
| [0071](adr/0071-modules-of-another-source-tree-public-entry-points-rules-over-a-scope-a-web-app-of-two-source-folders-and-a-replaceable-approval-routing.md) | Modules of another source tree: public entry points, rules over a scope, a web app of two source folders and a replaceable approval routing |
| [0072](adr/0072-field-protection-identity-numbers-encrypted-by-the-erp-under-a-purpose-per-column.md) | Field protection: identity numbers encrypted by the ERP under a purpose per column |
| [0073](adr/0073-a-servers-own-api-and-web-images-over-a-release-and-the-facts-of-an-image-described-by-its-source-tree.md) | A server's own api and web images over a release, and the facts of an image described by its source tree |
| [0074](adr/0074-changes-of-the-database-that-need-the-program-code-migrations-kept-in-the-migrations-history.md) | Changes of the database that need the program: code migrations, kept in the migrations history |
| [0075](adr/0075-files-of-a-record-kept-once-reached-by-the-rights-its-module-gives-and-filed-under-it-in-the-history.md) | Files of a record: kept once, reached by the rights its module gives, and filed under it in the history |
| [0076](adr/0076-taxes-of-a-client-worked-out-on-each-reading-from-the-companys-gst-registration-the-clients-place-and-the-statutory-store.md) | Taxes of a client: worked out on each reading, from the company's GST registration, the client's place and the statutory store |

New decisions use [0000-template.md](adr/0000-template.md).

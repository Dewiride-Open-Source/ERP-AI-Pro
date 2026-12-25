# Naming and namespaces

## Backend

| Thing | Pattern | Example |
|---|---|---|
| Building block assembly | `Dewiride.Erp.BuildingBlocks.<Concern>` | `Dewiride.Erp.BuildingBlocks.Endpoints` |
| Host assembly | `Dewiride.Erp.Host.<Name>` | `Dewiride.Erp.Host.Api` |
| Module assembly | `Dewiride.Erp.Modules.<Domain>.<Module>` | `Dewiride.Erp.Modules.Finance.Sales` |
| Contracts assembly | `Dewiride.Erp.Modules.<Domain>.<Module>.Contracts` | `Dewiride.Erp.Modules.Finance.Sales.Contracts` |
| Enterprise module assembly | `Dewiride.Erp.Enterprise.Modules.<Domain>.<Module>`, with `.Contracts`, `.UnitTests` and `.IntegrationTests` beside it ([ADR-0030](../adr/0030-community-and-enterprise-editions.md)) | `Dewiride.Erp.Enterprise.Modules.Finance.Payroll` |
| Assemblies of another source tree | the host, module and Contracts patterns above with the tree's root namespace (`ErpRootNamespace`) in place of `Dewiride.Erp` ([composing more modules](composing-more-modules.md)); its schemas, routes, flags and permissions follow the patterns below, which name no root | `Dewiride.Erp.Extension.Modules.Samples.Notebook` |
| AI companion module | `<Module>Ai` in the same domain, an Enterprise module | `Finance/SalesAi` |
| Test assemblies | `<assembly>.UnitTests`, `<assembly>.IntegrationTests` | `Dewiride.Erp.Modules.Finance.Sales.UnitTests` |
| Namespace | assembly name + folder path | `Dewiride.Erp.Modules.Finance.Sales.Invoices.Domain` |
| Module class | `<Module>Module` | `SalesModule` |
| DbContext | `<Module>DbContext` | `SalesDbContext` |
| Command / query | `<Verb><Noun>Command`, `Get<Noun>Query`, `List<Noun>Query` | `IssueInvoiceCommand`, `ListInvoicesQuery` |
| Handler | `<Command or Query name without suffix>Handler` | `IssueInvoiceHandler` |
| Endpoints class | `<Feature>Endpoints` | `InvoiceEndpoints` |
| Request / response | `<UseCase>Request`, `<Noun>Response` | `CreateDraftInvoiceRequest`, `InvoiceResponse` |
| Strongly-typed id | `<Entity>Id` record struct | `InvoiceId` |
| Error catalogue | `<Entity>Errors` static class | `InvoiceErrors.AlreadyIssued` |
| Options | `<Module>Options` bound from `Erp:<Domain>:<Module>` | `SalesOptions` |
| Prompt file | `<capability>.prompt.md` next to its handler | `suggest-sac.prompt.md` |
| Route | `/api/<domain>/<module>/<resource>[/{id}[/<action>]]` kebab-case, plural | `POST /api/finance/sales/invoices/{invoiceId}/issue` |
| Schema | `<domain>_<module>` | `finance_sales` |
| Table | plural PascalCase | `Invoices`, `InvoiceLines` |
| Column | PascalCase, PK `Id`; complex-type members `<Property>_<Member>` | `Name`, `Price_Amount`, `Price_Currency`, `Address_City` |
| Audit interfaces | `IAuditable`, `ISoftDeletable`, `IVersioned` in `Dewiride.Erp.BuildingBlocks.Kernel.Domain`; getter-only, `private set` on the entity | `sealed class Client : AggregateRoot<ClientId>, IAuditable, ISoftDeletable, IVersioned` |
| Soft-delete query filter | the constant `SoftDeleteFilter.Name` (`Dewiride.Erp.BuildingBlocks.Persistence.Conventions`) | `"SoftDelete"`; `query.IncludeDeleted()` |
| Money primitives | `Dewiride.Erp.BuildingBlocks.Kernel.Monetary` | `Money`, `Currency`, `Percentage` and their `[JsonConverter]`-attached `MoneyJsonConverter`, `CurrencyJsonConverter`, `PercentageJsonConverter` |
| Time primitives | `Dewiride.Erp.BuildingBlocks.Kernel.Time` | `FinancialYear`, `FinancialQuarter`, `FinancialPeriod`, `IndianStandardTime`, `FinancialYearJsonConverter` |
| Tax identifiers | `Dewiride.Erp.BuildingBlocks.Kernel.Taxation`; a static class per number that tidies what was typed and checks its form | `Gstins.TryNormalise`, `Tans.TryNormalise` |
| Contact details | `Dewiride.Erp.BuildingBlocks.Kernel.Contact` | `EmailAddresses.IsWellFormed`, `PhoneNumbers.TryNormalise` |
| Actor | `IActorContext`, `ActorIds`, `SystemActorContext` in `Dewiride.Erp.BuildingBlocks.Application.Actors`; `HttpActorContext` in `Dewiride.Erp.BuildingBlocks.Endpoints.Actors` | `ActorIds.System`, `ActorIds.Anonymous` |
| Error code | `<area>.<kebab-case-problem>` in ProblemDetails `code` | `request.invalid`, `query.invalid-field`, `concurrency.conflict`, `idempotency.key-reused` |
| Permission | `<domain>.<module>.<feature>.<action>` | `finance.sales.invoices.issue` |
| Background job | `<domain>.<module>.<job>`, three lower-case kebab segments of at most 128 characters, the first two a module's permission prefix (`JobTests.JobNames_AreUniqueAndUseTheirOwnersPrefix`, [ADR-0059](../adr/0059-background-jobs-a-persistent-queue-leases-ist-schedules-and-the-nightly-account-check.md)); an integration-event subscriber's delivery job under the prefix of the module that subscribes; a building block's job `platform.<its concern>.<job>` | `identity.users.directory-account-check`, `platform.email.send` |
| Integration event | a public sealed record in `<Contracts>/<Feature>/Events/`, named for its meaning; its `Name` `<domain>.<module>.<event>`, three lower-case kebab segments of at most 128 characters, unique, the first two the declaring module's permission prefix, never a version ([integration events](integration-events.md), [ADR-0060](../adr/0060-integration-events-per-module-outboxes-deliveries-as-job-runs-and-no-order.md)) | `InvoiceIssued`, `finance.sales.invoice-issued` |
| Integration publisher and subscriber | `<Event>Publisher` in `Integration/Publishers/` (an `IDomainEventHandler`); a name for what the subscriber does with the event in `Integration/Consumers/` (an `IIntegrationEventHandler<TEvent>`), because one event has several subscribers | `InvoiceIssuedPublisher`, `JoinerChecklistOpener` |
| Feature flag | `Erp.Modules.<Domain>.<Module>[.<Capability>]`; a building block capability `Erp.Platform.<Concern>.<Capability>`, declared with `AddErpPlatformFeature` | `Erp.Modules.Finance.Sales.EInvoicing`, `Erp.Platform.Identity.BearerTokens` |
| Configuration key | `Erp:<Domain>:<Module>:<Setting>` | `Erp:Finance:Sales:InvoicePrefix` |
| Key Vault secret | `Erp--<Domain>--<Module>--<Name>` | `Erp--Finance--Sales--IrpClientSecret` |
| OpenTelemetry source | `Dewiride.Erp.<Domain>.<Module>` | `Dewiride.Erp.Finance.Sales` |
| Test method | `Method_Condition_ExpectedResult` | `Issue_WhenAlreadyIssued_ReturnsAlreadyIssuedError` |

Route exemptions: `/api/auth/*` (authentication endpoints owned by the host) and `/api/platform/*` (platform modules). Health endpoints are `/healthz/live` and `/healthz/ready`.

## Frontend

| Thing | Pattern | Example |
|---|---|---|
| Workspace package | `@dewiride/erp-<name>` | `@dewiride/erp-web`, `@dewiride/erp-ui` |
| Feature folder | `features/<domain>/<module>/<feature>/` kebab-case | `features/finance/sales/invoices/` |
| Domain shared folder | `features/<domain>/_shared/` | `features/finance/_shared/` |
| Navigation manifest | `nav.ts` exporting one `<page>Navigation` per navigation entry, named after the page it opens and unique across the web app | `peopleNavigation`, `departmentsNavigation`, `systemInfoNavigation` |
| Route folder | mirrors the API resource; kebab-case segments, camelCase dynamic segments | `app/(app)/finance/sales/invoices/[invoiceId]/page.tsx` |
| Component file | kebab-case, PascalCase export | `invoice-table.tsx` → `InvoiceTable` |
| Loading skeleton | `components/<name>-skeleton.tsx`, exported through the module `index.ts` and rendered by the segment's `loading.tsx` | `attachments-overview-skeleton.tsx` → `AttachmentsOverviewSkeleton` |
| Server Function file | `server/actions.ts` (one exported function per mutation) | `issueInvoice` |
| Query file | `server/queries.ts` | `getInvoice`, `listInvoices` |
| Schema file | `forms/<name>.schema.ts` | `invoice-form.schema.ts` |
| Hook | `hooks/use-<name>.ts` or `.tsx` | `use-invoice-draft.ts` |
| AI capability folder (Enterprise features) | `<feature>/ai/<capability>/` kebab-case | `invoices/ai/invoice-extraction/` |
| Playwright spec | `e2e/tests/<domain>/<module>/<feature>.spec.ts` | `e2e/tests/finance/sales/invoices.spec.ts` |
| Page object | `e2e/pages/<domain>/<module>/<feature>.page.ts` | `e2e/pages/finance/sales/invoices.page.ts` |

## Git

- Branch `<type>/<sub-phase-id>[-<slug>]` — `feat/finance-sales-invoice-aggregate`.
- Commit `type(scope): imperative subject` — `feat(finance-sales): add invoice numbering series`; the body carries the sub-phase id.

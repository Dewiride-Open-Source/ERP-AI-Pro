# Composing more modules

Anybody who hosts the ERP can add modules of their own without changing this repository. A program of their own composes the Community's modules and theirs through the entry points the Community's own programs use, and a web app of their own is built from the Community's source folder and theirs, so an update of the Community is a newer version of it beside code that stays as it is ([ADR-0071](../adr/0071-modules-of-another-source-tree-public-entry-points-rules-over-a-scope-a-web-app-of-two-source-folders-and-a-replaceable-approval-routing.md)).

The tree that does this in this repository, [`backend/Tests/Extension`](../../backend/Tests/Extension/README.md) with the web app `frontend/tests/extension`, adds one module, `Samples/Notebook`, and is built and tested on every push to `main`. Start from it: every file named below exists there unless the text says otherwise.

| Part | The Community | A tree of its own |
|---|---|---|
| Modules | `Modules/<Domain>/<Module>`, listed in `Modules.All` (`Hosts/Composition`) | its own modules, listed after `Modules.All` |
| API program | `Hosts/Api` | a program that calls `AddErpApi` and `UseErpApi` with its list |
| Migrator program | `Hosts/Migrator` | a program that calls `MigratorApplication.RunAsync` with the same list |
| Test hosts | `ErpApiFactory`, `SqlTestDatabase`, `Tests/EndToEnd` | a factory, a test database and an end-to-end program over its list |
| Architecture rules | `Tests/Architecture/Dewiride.Erp.ArchitectureTests` over `CommunityScope` | the same rules over a scope of its own |
| Web app | `frontend/apps/web` | an app folder with a `src/` of its own, composed by `scripts/web/compose.ts` |
| API client | `frontend/packages/api-client`, generated from `docs/openapi/erp.json` | a client generated from its own program's document |
| Images | `api`, `web` and `proxy`, described by `infra/docker/images.json` | an api and a web image of its own, described by a file of the same shape, beside the Community's proxy |

Nothing of the Community is published as a package. A tree references the Community's projects and source files by path, so it keeps a checkout of this repository at the release it chose, for example as a git submodule.

## The backend tree

### The root namespace

`Directory.Build.props` at the root of the tree names its root namespace before it imports the Community's file:

```xml
<Project>

  <PropertyGroup>
    <ErpRootNamespace>Dewiride.Erp.Extension</ErpRootNamespace>
  </PropertyGroup>

  <Import Project="$([MSBuild]::GetPathOfFileAbove('Directory.Build.props', '$(MSBuildThisFileDirectory)../'))" />

</Project>
```

`backend/build/Layers.props` then treats `<root>.Modules.*` and `<root>.Host.*` as it treats the Community's: a module gets the ASP.NET Core framework reference and shows its internals to its two test projects, and a host restores with a lock file. Two things look for names that begin with `Dewiride.Erp.`, so a tree under another root namespace does them itself:

- it gives its meters and activity sources a name that does, because the telemetry exports only `Dewiride.Erp.*` beside those of the framework and its libraries ([observability](../guides/observability.md));
- it names `StronglyTypedIdConverter<TId>` in the entity configuration of a property whose id type another of its assemblies declares, because the convention finds the id types of the context's own assembly and of the `Dewiride.Erp.*` assemblies it references ([persistence](persistence.md)).

A tree inside `backend/`, as this one, also finds `Directory.Build.targets`, `Directory.Packages.props`, `global.json`, `nuget.config` and `.editorconfig` in the folders above it. A tree anywhere else brings those files itself: `Directory.Build.props`, `Directory.Build.targets` and `Directory.Packages.props` import the Community's, while `global.json`, `nuget.config`, `.editorconfig` and `.config/dotnet-tools.json` import nothing and are copies. The build output of both trees then lies in the Community's `backend/artifacts`, where the imported file puts it. Nothing in this repository proves such a place.

### The modules

- A module has the anatomy of every module ([module anatomy](module-anatomy.md)): `<root>.Modules.<Domain>.<Module>` with its `.Contracts` and its two test projects. It references Community `*.Contracts`, `BuildingBlocks.*` and the tree's own `*.Contracts`, never the implementation of a Community module ([dependency rules](dependency-rules.md)).
- Its id, schema, route prefix, feature flag and permissions follow the [naming table](naming-and-namespaces.md). They do not name the root namespace, so they share one space with the Community's, and `ModuleCatalog` and `PermissionCatalog` refuse a clash when the host starts. A domain of its own, such as `Samples`, keeps clear of the names the Community takes later.
- `scripts/scaffold/new-module.ts` writes Community modules only; a module of another tree starts as a copy of `Samples/Notebook`.

### The list

`ExtensionApi.Modules` is the list, `[.. CommunityModules.All, new NotebookModule()]`. The Community's modules come first, because the migrator applies the migrations in the order of the list. The class is public and lives in the program's assembly, because the tests start the program by a type of it. A tree with a migrator program too keeps the list in a library both programs reference, as the Community keeps `Modules.All` in `Dewiride.Erp.Host.Composition`.

### The API program

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi("erp", ErpOpenApiDocument.Configure);
builder.AddErpApi(typeof(ExtensionApi).Assembly, ExtensionApi.Modules);

var app = builder.Build();

app.UseErpApi();

app.Run();
```

- `AddErpApi` (`Dewiride.Erp.Host.Composition.Api`) composes what the Community's API composes, the job runner included; `UseErpApi` builds the [request pipeline](request-pipeline.md) and maps the health checks, the OpenAPI document, the sign-in routes and every module's routes.
- The program registers the OpenAPI document itself, with the name as a literal, because ASP.NET Core's source generator turns XML documentation into descriptions only for the `AddOpenApi` call it compiles. Registered inside `AddErpApi`, the document would describe the Community's modules and leave out those that only the program references.
- The assembly it hands over gives the version that the System information page and the telemetry report.
- Its project references `Dewiride.Erp.Host.Composition.Api`, `Dewiride.Erp.Host.Composition` and its modules, `Microsoft.AspNetCore.OpenApi`, which brings that generator, and `Microsoft.EntityFrameworkCore.Design` for `dotnet ef`.
- Its settings come from the sources the Community's program reads ([configuration](../configuration.md)); in Development its user secrets are those of a `UserSecretsId` of its own. Every value of the Community's `appsettings.json` besides the log levels is also the default in code, so the program needs no such file; without one, the framework logs at `Information`, except its lines that print a query string, a redirect's address or a file's name, which `AddErpTelemetry` keeps out of every program's log, as it does those that print the links it makes ([observability](../guides/observability.md)).

### The migrator program

```csharp
return await MigratorApplication.RunAsync(args, typeof(Program).Assembly, <the list>);
```

`MigratorApplication` (`Dewiride.Erp.Host.Composition.Migrator`) runs the migrations, the code migrations, the seeders and the retention sweeps of the list it is given ([migrations and seeding](../guides/migrations.md)). Of the store's Key Vault references it opens the two connection strings alone. A program whose code migrations or seeders need another secret, such as the key that protects the values they save, names its settings in a fourth argument, `["Erp:<Domain>:<Module>:<Setting>"]`, and whoever runs it grants the migrator's identity that secret by its name in `ERP_AZURE_MIGRATOR_FURTHER_SECRETS` ([Azure bootstrap](../operations/azure-bootstrap.md), section 5); every other reference still reads as empty. The key of the [field protection](field-protection.md) also reaches the migrator of the local compose stack and of the smoke test, and `TestDatabaseHost` gives every test database the key of the test process. The example tree has no program of its own for it: `ComposedMigratorTests` makes the same call, a further secret included.

### An image

A server runs an api image, a web image or both of a tree's own in place of the release's ([deploy runbook](../operations/runbooks/deploy.md#images-of-the-servers-own), [ADR-0073](../adr/0073-a-servers-own-api-and-web-images-over-a-release-and-the-facts-of-an-image-described-by-its-source-tree.md)). This repository builds images of the Community's programs only; their Dockerfiles, `infra/docker/api.Dockerfile` and `web.Dockerfile`, are the pattern, because the stack finds the same things at the same paths in either:

| Image | What the stack finds in it |
|---|---|
| api | the API program as its entry point, listening on 8080 as the user `app` (1654); the migrator program as `/app/migrator/Dewiride.Erp.Host.Migrator.dll`, which the `migrator` service starts, so the project of a tree's own sets `AssemblyName` to that name; the Community's health probe under `/app/probe/`, run by the image's health check; the folder `/home/app/.local/share/ERP-AI-Pro/DataProtection-Keys`, owned by `app` with mode 0700 |
| web | the composed app under `/app/apps/web`, whose `.next/cache` the production stack replaces with a temporary folder; `node apps/web/server.js` as its command, listening on 3000 as the user `node`; a health check on `/healthz` |
| both | the licence files and the third-party notices in `/usr/share/doc/erp-ai-pro/`; the labels of `images.json`, and in `org.opencontainers.image.version` the version the image is named by, such as `1.2.3` |

`infra/docker/images.json` of the tree describes its images, and every script that checks them reads it from the folder `--root` names:

| Command | What it does |
|---|---|
| `node scripts/notices/generate.ts --root <tree>` | writes the third-party notices of the described images into the tree's `infra/docker/notices/<image>/`; `drift.ts` compares them |
| `node scripts/checks/image-contents.ts <image> --image api --root <tree>` | checks every layer of a built image, its labels and its licence files |
| `node scripts/checks/compose-smoke.ts --root <tree>` | runs the local stack with the tree's images, tagged `IMAGE_TAG`, beside the Community's proxy of the same tag |
| `node scripts/notices/sbom.ts <image> --image api --version <version> --output <file>` | writes the SBOM of a built image from what the image itself holds |

An image leaves out `Microsoft.Identity.Client.NativeInterop`, which SqlClient asks for on Windows alone: the Community's two programs reference that package with `ExcludeAssets` `all` ([ADR-0069](../adr/0069-net-11-for-the-backend-and-node-26-for-the-web.md)), `scripts/checks/image-contents.ts` refuses an image that holds it, and a program of another tree does the same before it goes into one. The example's program does not, because it is part of no image.

## Migrations

A module of the tree changes saved values that SQL cannot change with a [code migration](../guides/migrations.md#a-change-that-needs-the-program), as `TidyNoteNames` of the example does. From then on a program that has the schema it is registered under, but not its id, refuses the database. A program without that schema never looks there, so a change that other programs would misread, such as one of the Community's own tables, is registered under a schema they all have, such as `audit`.

Every command of `scripts/ef/ef.ts` works on the contexts of another tree with two more options, which go together: the contexts are found in the `Persistence` folders of the tree's modules, and built by the API program that composes them.

```bash
node scripts/ef/ef.ts add <Name> --context samples-notebook --tree backend/Tests/Extension --startup-project Hosts/Api/Dewiride.Erp.Extension.Host.Api
node scripts/ef/ef.ts pending --all --tree backend/Tests/Extension --startup-project Hosts/Api/Dewiride.Erp.Extension.Host.Api
```

## Tests

- **The API.** `ExtensionApiFactory : ApiFactory<ExtensionApi, ExtensionApiFactory>` starts the program as `ErpApiFactory` starts the Community's, with the same methods (`WithFeature`, `WithConfiguration`, `WithKestrel` and the rest, [testing](../guides/testing.md)).
- **The database.** `ExtensionTestDatabase() : SqlTestDatabase(ExtensionApi.Modules)` holds the schemas of the whole list. Every test project that starts the program declares it and `BlobTestContainer` as assembly fixtures.
- **The end-to-end host.** `EndToEndHost.RunAsync<ExtensionApi, ExtensionApiFactory>(args, Environment.GetEnvironmentVariable, ExtensionApi.Modules, ExtensionApiFactory.ForEnvironment)` is the whole program Playwright starts, with the sign-in and seeding routes of the Community's end-to-end host.
- **The architecture rules.** `ExtensionScope : ArchitectureScope` names the root namespace, the tree's folder, the module list and a running host, and `RuleTests.cs` declares one class per rule set, such as `public sealed class LayerTests(ExtensionScope scope) : LayerRules(scope), IClassFixture<ExtensionScope>;`. A rule set without a class runs nowhere, so `RuleSetTests` fails while the project lacks a class for one, also for a rule set that an update of the Community brings. The rules look at the tree's own assemblies, modules and files; the routes, jobs and tables of the host they look at whole. They hold for a tree without a module too. The scope finds the tree's assemblies by its root namespace, so it is given a program that bears another name besides them, as the migrator of an image does: `[.. BuiltAssemblies(Root), Assembly.Load("Dewiride.Erp.Host.Migrator")]`.

## Replacing who an approval request goes to

A module may decide whom each step of an approval request waits for, with `services.ReplaceApprovalRouting<TRouting>()` in its `AddServices`; `HumanResourcesRouting` of the example does ([approvals](approvals.md#replacing-the-routing)).

## The web app

The app is a folder of the Community's pnpm workspace (`frontend/tests/extension`), because the files it takes from the Community resolve their packages there. Its own files are in `src/`, laid out as every web module is ([module anatomy](module-anatomy.md)):

| File | What it holds |
|---|---|
| `package.json` | the dependencies of `apps/web` that the composed files import, and `sideEffects`, which names `./instrumentation-client.ts` where composing writes it |
| `next.config.ts`, `postcss.config.mjs` | the Community's, re-exported |
| `tsconfig.json` | `"@/*": ["./src/*", "../../apps/web/src/*"]`, the app's folder first, and the path of the app's own API client, without a file ending: TypeScript takes one that ends in `.js` as that file and finds no types |
| `eslint.config.mjs` | the Community's rules, without the composed files and the generated client |
| `.gitignore` | everything composing and generating write |
| `src/features/registry.ts` | the menu's pages and the header's controls, the Community's and its own |
| `src/features/<domain>/<module>/`, `src/app/(app)/<domain>/<module>/` | the module's code and its routes |

### Composing

`node scripts/web/compose.ts [<app folder>]` (`pnpm compose`, part of `dev` and `build`) writes into the app's folder what Next.js reads from one folder alone: the routes and entry files (`app/**`, `proxy.ts`, the instrumentation) of both source folders, and the Community's `public/`. Every other file stays where it is and is found through the `@/*` path. The files it wrote are listed in `.composed.json`, and the next run removes them first.

It refuses, naming each file and leaving the app's folder as it was:

- a file of its own that an import names as it names a Community file, `src/features/registry.ts` aside, and a module folder the Community has. Two paths are one name when they differ only in upper and lower case, in the ending of a code file or in being a folder's index: `shared/auth/session.tsx` and `shared/auth/session/index.ts` are both `@/shared/auth/session`. The own folder is searched first, so such a file would replace the Community's unseen, and an update of the replaced one would go unnoticed;
- a missing `src/features/registry.ts`;
- a file at a place it writes to that it did not write: `app/`, `public/`, `proxy.ts` and the instrumentation at the app's root are written by it alone, so an app of its own adds no public file.

### The registry and the header

`src/features/registry.ts` imports the Community's by its relative path, the one import that may leave a source folder (rule I8 of the [register](dependency-rules.md#rule-register)), and exports two lists:

- `navigation`, one entry per page of a module that the menu lists, which the menu, the page search and the start page show to whoever holds its permission while its flag is on;
- `headerControls`, one `HeaderControl` (`id`, `control`, `skeleton`, `featureFlag`, `permission`) per control, a component without properties, shown under the same conditions between the page search and the account menu, in the order of the list. A phone's header has room for one icon button beside the Community's.

The header is on every page, so each control stands in a boundary of its own (`shared/layout/header-control-boundary.tsx`) and one that fails is missing alone. A control that reads nothing is part of the page's first HTML. One that reads its API is an asynchronous component and names its `skeleton`, which stands in its place until the answer arrives, so no page waits for it while it loads. After a Server Function that calls `refresh()`, though, React shows the refreshed page only once the control has its answer too, so its read has to be quick. `NotesLink` of the example reads the number of notes.

### The API client

The app needs a client of its own program's document. A signed-in person's permissions arrive as a list of names, and the generated client drops a name it does not know, so with the Community's client nobody would hold the permission of the app's own module and its page would stay hidden.

```bash
cd backend && ERP_OPENAPI_SNAPSHOT=update dotnet test --project Tests/Extension/Modules/Samples/Notebook/Tests/IntegrationTests/Dewiride.Erp.Extension.Modules.Samples.Notebook.IntegrationTests/Dewiride.Erp.Extension.Modules.Samples.Notebook.IntegrationTests.csproj --filter-class "*ComposedDocumentTests"
cd .. && node scripts/api-client/generate.ts --document backend/artifacts/openapi/extension.json --package frontend/tests/extension/api-client
```

The example's document and client are git-ignored and written again by every run of `scripts/web/prove.ts`. A tree whose contract others rely on commits both, as the Community does, and `node scripts/api-client/drift.ts --document <document> --package <folder>` fails when the client is not the one its document gives. The package's `package.json` states the licence of the tree, which both commands leave as it is.

### The checks

`node scripts/checks/feature-boundaries.ts frontend/tests/extension/src` holds the second source folder to the rules of the first, `pnpm lint` covers the package with the workspace, and `next build` checks its types. `pnpm test:unit` runs the tests of its pure modules (`src/**/*.test.ts`), whose `@/` imports resolve through the `@/*` path of its `tsconfig.json`, in both source folders.

Of the repository checks, `folder-size.ts`, `comment-policy.ts`, `secret-patterns.ts`, `licences.ts` and `advisories.ts` (`scripts/checks`) read another checkout than this one with `--root <folder>`, and the last two another pnpm workspace with `--workspace <folder>`.

A workflow of another repository that has this one checked out below it uses the composite actions of `.github/actions` by their path: `setup-backend` restores the `backend` folder of the repository the workflow runs for, `setup-frontend` installs the pnpm workspace of its `directory`, `start-sql-server` and `start-azurite` start what the tests need, and `write-compose-secrets` writes the secrets of the local stack beside the compose files the action lies with.

### What the audit trail shows

A change of a record of another tree is recorded, listed and exported like every other, but the page `/platform/audit` names the Community's kinds of record alone (`features/platform/audit/changes`): it shows such a change under its change key, such as `samples.notebook.notes`, and its filter by kind of record does not offer that key.

## Where it is proven

| What | By | Runs in |
|---|---|---|
| The program has the Community's routes and the module's, its flag, permissions, OpenAPI descriptions, schema and migration, keeps the framework's lines that print a query string, a download link, a redirect's address or a file's name out of its log, and routes approval requests by the replacement | the four test classes of `Samples/Notebook`'s integration tests under `Composition/` | ci-backend and `verify.ts`, with all .NET tests |
| Every rule set runs and holds for the tree, and a planted breach is reported | `Dewiride.Erp.Extension.ArchitectureTests` | the same |
| The tree's migrations match its model | `ef.ts pending --all` with `--tree` | ci-backend and `verify.ts` |
| What composing writes and refuses | `scripts/web/tests/*.test.ts` | ci-frontend and `verify.ts` |
| The second source folder keeps the structure and import rules | `scripts/checks/feature-boundaries.ts frontend/tests/extension/src` | the same |
| A unit test of the app loads what its subject imports by `@/` from the first source folder that holds it | `packages/config/cli/resolve-source-alias.test.mjs` and the example's `notes.list.test.ts`, run by `pnpm test:unit` | the same |
| The client of the example is the one its document gives | `scripts/api-client/drift.ts`, run by `node scripts/web/prove.ts` | the job "Web app of two source folders" of the e2e workflow and `verify.ts` |
| What a described image must hold, state and carry in its notices and its SBOM, for the Community's tree and another | `scripts/checks/tests/image-contents.test.ts` and `compose-smoke.test.ts`, `scripts/notices/tests/*.test.ts` | ci-backend, docker-build and `verify.ts` |
| Which pnpm workspace the licence and the advisory check read | `scripts/checks/tests/licences.test.ts` and `advisories.test.ts`, against a stand-in for pnpm | ci-backend and `verify.ts` |
| How a server deploys, replaces, refuses and leaves images of its own | `scripts/deploy/tests/release-decisions.sh`, against stand-ins | docker-build and `verify.ts` |
| The page is in the menu, the page search and on the start page, opens behind its flag and permission, and its control stands in the header and is missing alone while its API does not answer | `frontend/e2e/extension`, run by `node scripts/web/prove.ts --e2e` | the job "Web app of two source folders" of the e2e workflow; `verify.ts` builds the app, and runs the specs with `--e2e` |

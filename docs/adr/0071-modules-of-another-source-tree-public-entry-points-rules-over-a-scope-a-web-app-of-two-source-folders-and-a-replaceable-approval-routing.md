# ADR-0071: Modules of another source tree: public entry points, rules over a scope, a web app of two source folders and a replaceable approval routing

Status: accepted
Date: 2026-12-25

## Context

- **The roadmap item** `business-building-blocks-edition-extension-points` asks that a program outside this repository's own hosts can compose the Community's modules and more, that a web app can be built from two source folders, that the architecture and import rules run over a given list and folder, and that a module can replace whom an approval request goes to.
- **The Community reason.** The ERP is free software that anybody may host and extend. A module of somebody's own used to mean a change of this repository: its module list, its API program, its web registry. Such a copy conflicts with every update, so whoever keeps one either stops updating or gives the module up.
- **What stood in the way.** The API and the migrator kept their composition in their own programs and internal types, so a second program had to copy it. ASP.NET Core turns XML documentation into OpenAPI descriptions with a source generator, which handles the `AddOpenApi` call of the project it compiles and no other. The architecture tests and the import rules named the Community's assemblies and its one source folder. Next.js reads routes and entry files from one `app` folder and resolves nothing outside the folder of the lock file. The generated client drops a name it does not know from a list of names, so a permission of a module it was not generated with never reaches the web app.
- **Who decides an approval** was settled inside the building block (ADR-0068): the asker's manager, or the holders of a role. A company whose approvals go elsewhere had no place to say so.
- **The rule for extension points** (ADR-0030): one exists here for a Community reason, with a Community implementation and a Community test. The Enterprise edition composes through the same points as anybody else, and nothing here names what it adds.
- **Owner decision (2026-12-25).** This item is done before the encryption of identity numbers and before the Enterprise edition is composed.

## Decision

- **Each program is a call that takes a module list.** `AddErpApi(hostAssembly, modules)` and `UseErpApi()` (`Dewiride.Erp.Host.Composition.Api`) are the whole API, its job runner included, and `MigratorApplication.RunAsync(args, hostAssembly, modules)` (`Dewiride.Erp.Host.Composition.Migrator`) the whole migrator. The Community's two programs hold nothing beside these calls over `Modules.All` and the registration of the next point, so what they compose and what another program composes cannot drift apart.
- **A program registers its OpenAPI document itself**, `AddOpenApi("erp", ErpOpenApiDocument.Configure)`, because only then does the generator describe it.
- **A tree names its root namespace once.** `ErpRootNamespace`, set before the Community's `Directory.Build.props` is imported, gives the projects of the tree what the Community's modules and hosts get.
- **What must hold in every program is code, not a settings file.** Some of the framework's lines print what a request carries: its query string, and with it the token of a download link; the link itself as it is made; the address of a redirect; the name of a file it sends. Only the settings files of the Community's program held them back, and in Development not the last two; `AddErpTelemetry` now filters them all in code. Only a level set for one logging provider, or for one kind of result, would let them in.
- **The architecture rules are a library over a scope.** `Dewiride.Erp.ArchitectureRules` holds the rules; an `ArchitectureScope` gives them a root namespace, a source folder, the host's module list and a running host. The rules look at the tree's own code alone and at what the host composes whole. A test project declares one class per rule set, so every rule keeps running, and being named, in the project that owns the tree; `RuleSets.WithoutAClassIn` names the sets it has no class for, and a test of the project fails on any.
- **`scripts/ef/ef.ts` and `scripts/checks/feature-boundaries.ts` take the folder** they work on, the Community's by default.
- **The web app is composed by copying what Next.js reads from one folder and finding the rest by path.** `scripts/web/compose.ts` copies the routes and entry files of both source folders, and the Community's public files, into the app's folder; every other file is found through the `@/*` path, the app's own folder first. It refuses an own file that an import would name as it names a Community file (the same path, another ending of a code file, the index of a folder), so an update of the Community never leaves a replaced file behind unnoticed, and a refused run changes nothing.
- **The registry is the one file an app replaces.** It exports the menu's entries and, new here, the header's controls, each behind an optional flag and permission, and an app's own registry lists the Community's and its own. Its import of the Community's registry is the one relative import that may leave a source folder (rule I8).
- **A control of the header stands in a boundary of its own**, `catchError` of `next/error`: the header is on every page, and what one module adds to it must take no page down when it fails. A control that reads its API also stands in a `Suspense` whose fallback is the skeleton its entry names, which the type `HeaderControl` asks for when the control is asynchronous, so no page waits for it while the page loads. A control that reads nothing stands in none, because React may send what a `Suspense` holds after the page's first HTML even when it is ready, and the header would move.
- **An app has the client of its own program's document**, generated by the same script from the document its program's tests write.
- **The routing of approvals is one replaceable service.** `IApprovalRouting` answers one plan per step when a request is submitted; `DeclaredStepsRouting` is the default, and `services.ReplaceApprovalRouting<TRouting>()` replaces it once per host. What no routing may change stays in the block: `ApprovalPlanLimits` refuses a plan nobody could decide, which fails the submission and saves nothing, and `DecisionRights` lets nobody decide a request they asked for or submitted.
- **One example tree is the proof and the pattern.** `backend/Tests/Extension` and `frontend/tests/extension` add the module `Samples/Notebook` the way an outsider would. They are built and tested on every push, the web app in a real browser, and are part of no image ([composing more modules](../architecture/composing-more-modules.md)).

## Options rejected

- **Loading modules at run time from a plug-in folder**: the migrations, the OpenAPI contract, the typed client and the web pages all come from the list at build time, a module built against another version would fail only once it runs, and a folder a server loads code from is one more thing to protect.
- **Publishing the Community as NuGet and npm packages**: Next.js takes no routes from a package, and every building block would become a published surface with versions of its own. A checkout at one release pins everything together.
- **A copy of this repository that merges each update**: the module list, the programs and the registry are the files every new module of the Community changes too, so each update is a conflict.
- **A second web app beside the first (multi-zones)**: moving between zones loads the page anew, and the menu, the page search, the sign-in and the theme would exist twice.
- **One route file per Community page that re-exports it**: each new page of the Community would need one, and a forgotten one is a page that is missing without an error.
- **Letting an own file replace any Community file**: it would adapt anything, and an update that changes the replaced file would go unnoticed.
- **Approval routes as settings**: rules by amount, department or stage are a workflow engine with pages of its own; a port with one method is what a company with one rule of its own needs.

## Consequences

- **A module of one's own needs no change here**: a tree lists it after the Community's, and updating the Community is moving its checkout.
- **The audit trail page does not name another tree's records.** Their changes are recorded, listed and exported, under the change key instead of a name, and the page's filter by kind of record does not offer them: the names live in the page's own code. Bringing them in through the registry waits for the first module that needs it.
- **The entry points are used outside this repository but promise no compatibility.** A change of one changes the example tree in the same commit, which shows whoever composes more what to change when they update.
- **Every push builds a second API program and a second web app**; the job "Web app of two source folders" is part of what `Playwright` requires.
- **Not proven here**: a tree outside `backend/`, which brings the shared build files itself, and an image of such a program.
- **An app of its own adds no public file**, because `public/` holds the Community's alone, and the scaffolder writes Community modules only.
- **A routing that names a person who has left** still gets its step decided: an administrator may decide any request but their own (ADR-0068).

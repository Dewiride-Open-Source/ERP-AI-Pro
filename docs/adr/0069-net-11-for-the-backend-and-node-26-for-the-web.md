# ADR-0069: .NET 11 for the backend and Node 26 for the web

Status: accepted
Date: 2026-12-24

## Context

- **The owner asked for both moves on 2026-12-24.** ADR-0003 targets .NET 10 and refuses a short-term-support runtime for production code; ADR-0007 puts the web workspace on Node 24.
- **.NET 11 is supported as long as .NET 10.** dotnet/core's `releases-index.json` ends the support of both on 14 November 2028: .NET 11 (11.0.0 of 10 November 2026) is a standard-term release with 24 months, .NET 10 a long-term one with 36. The reason for ADR-0003's rule, a runtime whose support ends before the one it replaces, does not hold for this release.
- **Node 26 is the long-term-support line.** nodejs/Release's `schedule.json` gives it long-term support since 28 October 2026, maintenance from 20 October 2027 and its end on 30 April 2029; Node 24 has been in maintenance since 20 October 2026 and ends on 30 April 2028.
- **What .NET 11 changes for this API**, read in the sources of the shipped release (dotnet/dotnet, tag v11.0.1):
  - `WebApplicationBuilder` adds `CsrfProtectionMiddleware` directly after routing. On an endpoint whose antiforgery metadata requires validation (`POST /api/auth/logout`) it judges a request that changes data by `Sec-Fetch-Site`, or by `Origin` when that header is absent, and records the verdict in `IAntiforgeryValidationFeature`. It refuses nothing itself, but a refused verdict makes every later read of the form throw, `HttpRequest.HasFormContentType` included.
  - With an explicit `UseRouting` and without an explicit call, authentication and authorization run directly after routing; .NET 10 ran them ahead of the whole pipeline.
  - The built-in validation reports a rule about a whole object that names no member under that object's path, for an `IValidatableObject` and for an attribute that overrides only `bool IsValid(object?)` too. Its generator covers internal types beside public ones, and reports the type of an endpoint parameter it cannot reach as `ASP0034`.
  - A rejected `SlidingWindowRateLimiter` lease carries `RetryAfter`.
  - Hosting writes the OpenTelemetry tags of the server span itself. Its `url.query` hides the values of six well-known parameter names only, not the `link` of a download; `OpenTelemetry.Instrumentation.AspNetCore` overwrites the tag with every value `Redacted` on each span that is exported.
  - The OpenAPI generator writes version 3.1.2, sorts tags and response codes, and describes a status a route declares with two types as an `anyOf` of both.
  - `IStartupValidator` is obsolete in favour of `IAsyncStartupValidator`.
  - `dotnet test` passes every test project a results folder of its own, `backend/artifacts/test/<project>/debug`, and refuses a second one.
  - EF Core 11 begins the command of an `ExecuteDelete` with `SET NOCOUNT OFF`, and names the class of a new migration after its file.
  - `MigrateAsync` only logs a model change no migration captures (`OldMigrationVersionWarning`) while an older major version of EF Core wrote the context's model snapshot, as EF Core 10 wrote every one here; it raises `PendingModelChangesWarning` only once EF Core 11 has written the snapshot.
  - On Intel and AMD, .NET 11 starts only on a processor that supports x86-64-v2 (SSE4.2 and POPCNT among its instructions).
  - Microsoft publishes the chiseled runtime images on Ubuntu 26.04 (`resolute`) and none on Ubuntu 24.04.
- **Node 26 distributes no Corepack**, and its container image holds no Yarn: npm is the only package manager in it.

## Decision

- **The backend targets `net11.0` everywhere.** `global.json` pins the SDK feature band 11.0.1xx. Every framework-versioned package and `dotnet-ef` stay on the 11 line, and `.github/dependabot.yml` ignores the majors of each of them, of the SDK and of the runtime images.
- **ADR-0003's rule gives way for .NET 11 alone.** A preview or release candidate still never runs production code, and the next standard-term release needs a decision of its own.
- **The web app, the scripts, CI and the web image run on Node 26.** `devEngines.runtime`, `actions/setup-node`, the image and the major of `@types/node` move together.
- **The API image is built on `aspnet:11.0-resolute-chiseled-extra` and the web image on `node:26-slim`**, both pinned by digest.
- **The request token decides whether a request that changes data is the person's own** (ADR-0033), never the framework's origin check:
  - the token is checked on every route the session cookie signs in, the origin check runs only on an endpoint that asks for validation;
  - the token belongs to one person's session, the origin check lets a request with neither header pass;
  - a refused token answers the problem `antiforgery.token-missing` or `antiforgery.token-invalid`, which the web app renews and repeats.

  The origin check stays switched on (`DisableCsrfProtection` is never set), and `AntiforgeryValidationMiddleware` clears its verdict before it reads the token, so a refusal is always the token's.
- **Authentication and authorization stay explicit calls**, because they belong after the request timeouts and the sign-in limit.
- **Every declaration of one status on a route carries the same type**, its module group's and `RequireIdempotencyKey`'s included. `RequireIdempotencyKey` therefore declares its 400 as the validation problem the module groups declare, so the contract holds one schema for it and the generated client one type.
- **A model change no migration captures still stops the migrator** (ADR-0021), whichever version of EF Core wrote the snapshot: `ModuleDbContextRegistration.Configure` raises `OldMigrationVersionWarning`.

## Consequences

- **The next moves.** .NET 12, the next long-term release, is due in November 2027, and the backend moves to it before 14 November 2028. The web leaves Node 26 before 30 April 2029.
- **A signed-in caller learns when to try again.** `Retry-After` of a rejected request is the time until a permit of the caller's own window returns, where one segment of the window stood in for it.
- **Nobody has to sign in again.** The key ring, the session cookie and the token cache keep their formats.
- **The server's processor supports x86-64-v2**; the host runbook names the check for another server.
- **Test results** of `dotnet test` lie under `backend/artifacts/test/`, where the coverage gate and CI read them.
- **Earlier decisions this changes.**
  - [ADR-0003](0003-dotnet-10-slnx-cpm-lock-files.md): the target framework, the rule against short-term-support runtimes for this release, and the next move.
  - [ADR-0007](0007-nextjs-app-router-feature-folders.md): the workspace's Node version.
  - [ADR-0017](0017-http-conventions-openapi-snapshot-and-generated-client.md): the validation generator covers internal request records too, so `public` is this project's convention alone, which `RequestRecordTests` holds.
  - [ADR-0018](0018-transport-security-and-the-request-pipeline-order.md): the reason for calling authentication and authorization explicitly.
  - [ADR-0019](0019-rate-limiting-reference-data-caching-and-health.md): a rejected lease of the actor's sliding window reports its own wait, so one segment of the window is the estimate only for a rejected concurrency lease, which reports none.
  - [ADR-0021](0021-migrator-program-and-seeding.md): the migrator validates its options through `IAsyncStartupValidator`, the refusal of a model change no migration captures is configured rather than EF Core's default alone, and the scripts run on Node 26.
  - [ADR-0022](0022-attachments-in-azure-blob-storage.md): the migrator's options validation, as for ADR-0021; and a download link's token stays out of the traces only because the OpenTelemetry instrumentation overwrites what the framework recorded, which `TelemetryTests.Get_AttachmentContent_ExportsNoSpanOrLogCarryingTheLinkToken` proves.
  - [ADR-0025](0025-forms-typed-submissions-and-form-composites.md): the key of an `IValidatableObject` result that names no member is the path of its object, and a class-level attribute may override only `bool IsValid(object?)`.
  - [ADR-0030](0030-community-and-enterprise-editions.md): `Microsoft.Identity.Client.NativeInterop` 0.20.8, the version this move brings, carries the MIT licence, where its earlier versions carried terms that forbid distributing it.
  - [ADR-0033](0033-antiforgery-for-requests-the-session-cookie-signs-in.md): the framework's origin check runs beside the token.
  - [ADR-0044](0044-npm-advisory-gate-and-eslint-10.md): `overrides` on the `eslint` peer of the three plugins (`<plugin>>eslint:peer`) allow ESLint 10, where `peerDependencyRules.allowedVersions` did, and leave the workspace with `@eslint/compat`.
  - [ADR-0053](0053-the-release-public-images-a-dependabot-gate-attestations-verified-on-the-server-and-the-deployment-scripts.md): the published hosts leave `Microsoft.Identity.Client.NativeInterop` out because SqlClient asks for it on Windows alone, not because of its licence.
  - [ADR-0067](0067-opentelemetry-1-21-brings-system-diagnostics-diagnosticsource-11-to-the-net-10-hosts.md): .NET 11's shared framework holds `System.Diagnostics.DiagnosticSource` 11, so the hosts carry no copy of their own and its security fixes arrive with the runtime.

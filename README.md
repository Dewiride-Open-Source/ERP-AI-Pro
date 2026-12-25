# ERP-AI-Pro

The open-source Community edition of ERP-AI-Pro, the ERP of a small Indian private-limited software company, built by [Dewiride Technologies Private Limited](https://github.com/Dewiride-Open-Source) and licensed under the GNU Lesser General Public License version 3 only (LGPL-3.0-only). A modular monolith on .NET 11 with a Next.js 16 web application, signed in through Microsoft Entra ID, configured from Azure App Configuration and Key Vault, keeping attachments encrypted in Azure Blob Storage, and deployed with Docker Compose on the company's own server.

The roadmap runs from user management through clients, vendors, GST-compliant finance, Indian statutory payroll, timesheets, HR and integrations. The Community edition carries the AI foundation (the connection to the AI service, the prompt library and tool registry, evaluation and safety); the AI features themselves are Enterprise modules. See [docs/roadmap/ROADMAP.md](docs/roadmap/ROADMAP.md) for what is done, in progress and planned.

## Stack

| Layer | Technology |
|---|---|
| Backend | .NET 11, ASP.NET Core minimal APIs, EF Core, modular monolith (one schema per module) |
| Frontend | Next.js 16 App Router, React 19, TypeScript, Tailwind CSS 4, shadcn/ui, light + dark theme |
| Identity | Microsoft Entra ID (workforce tenant), backend-for-frontend cookie session |
| Data | SQL Server (owner's instance for development), Azure SQL in production |
| Files | Azure Blob Storage (one Entra-only account per environment), encrypted by the API before upload and streamed back through it; the Azurite emulator for tests and the local containers |
| Configuration | Azure App Configuration (labels per environment) + Azure Key Vault |
| Observability | OpenTelemetry, Aspire dashboard locally |
| Testing | xUnit v3 on Microsoft.Testing.Platform, ArchUnitNET, Playwright (desktop + mobile, light + dark) |
| Delivery | GitHub Actions, Dependabot, CodeQL, Docker Compose on Ubuntu |

## Repository map

```
backend/     .NET solution — BuildingBlocks/, Hosts/{Api,Composition,HealthProbe,Migrator}, Modules/<Domain>/<Module>/, Tests/
frontend/    pnpm workspace — apps/web (Next.js), packages/{api-client,config,ui}, e2e (Playwright), tests/extension (a web app that adds a module)
infra/       Dockerfiles and Compose files
scripts/     roadmap CLI, verification runner, repository checks, API client generation, module scaffolder (Node 26, zero dependencies)
docs/        roadmap, architecture, guides, operations, ADRs, contributor licence agreements (cla/), configuration and routing registers, the OpenAPI document
.github/     workflows, composite actions, Dependabot, CodeQL configuration, templates
```

## Quick start

Prerequisites: .NET SDK 11, Node.js 26, pnpm 12 (`npm i -g pnpm@12`), Docker Desktop, SQL Server 2025 Developer, and the Azure CLI signed in to the Dewiride tenant (the API keeps attachments in the development storage account as your own identity). The API refuses to start without its database connection string, the attachments storage endpoint and the attachments and field protection keys, which come from App Configuration or `dotnet user-secrets`, and without its sign-in settings, which come only from the App Configuration store: `dotnet run` needs `APPCONFIG_ENDPOINT` in the API's user secrets and an `az login` session that can read the store and the local-dev vault. [docs/guides/local-development.md](docs/guides/local-development.md) sets them up, including the Azurite container and the two variables the backend tests need (`ERP_TEST_SQL_CONNECTION`, `ERP_TEST_BLOB_EMULATOR_HOST`); a run without the store starts only with the throwaway sign-in values of its section [Sign-in](docs/guides/local-development.md#sign-in), and such a run can never sign anyone in.

```bash
# API on http://localhost:5080 (health, /scalar; every other API route needs a session, so use it through the web app)
cd backend && dotnet restore && dotnet build --no-restore && dotnet run --project Hosts/Api/Dewiride.Erp.Host.Api

# Web app on http://localhost:3000 (redirects to /login)
cd frontend && pnpm install --frozen-lockfile && pnpm dev
```

## Everyday commands

| Task | Command |
|---|---|
| Backend build + tests | `cd backend && dotnet build -warnaserror && dotnet test --solution Dewiride.Erp.slnx` (needs `ERP_TEST_SQL_CONNECTION`, `ERP_TEST_BLOB_EMULATOR_HOST` and Azurite running) |
| Frontend lint, typecheck, build | `cd frontend && pnpm lint && pnpm typecheck && pnpm build` |
| API contract + web client | `node scripts/api-client/generate.ts` (refreshes `docs/openapi/erp.json` through the API test host, so it needs the same two test variables, and regenerates `frontend/packages/api-client`) · `node scripts/api-client/drift.ts` |
| End-to-end tests | `cd frontend && pnpm e2e` (installs browsers with `pnpm e2e:install`) |
| Containers | `docker compose -f infra/compose/compose.yaml -f infra/compose/compose.override.yaml up -d --build --wait` (needs the git-ignored secret files under `infra/compose/secrets/`) |
| Roadmap | `node scripts/roadmap/roadmap.ts next` · `start <id>` · `done <id>` · `build` · `check` |
| Full verification | `node scripts/verify/verify.ts [--e2e] [--docker]` |

## Documentation

Start at [docs/README.md](docs/README.md): architecture overview, module anatomy, dependency rules, naming, guides and the architecture decision records. To run the ERP with modules of your own beside these, read [composing more modules](docs/architecture/composing-more-modules.md). Contributions follow [CONTRIBUTING.md](CONTRIBUTING.md) and the [Code of Conduct](CODE_OF_CONDUCT.md); security reports follow [SECURITY.md](SECURITY.md).

## Editions

| Edition | What it is |
|---|---|
| Community | This repository, licensed LGPL-3.0-only. |
| Enterprise | The Community edition plus proprietary modules that Dewiride Technologies Private Limited develops in a private repository, every AI feature among them. |

Every roadmap item in [docs/roadmap/ROADMAP.md](docs/roadmap/ROADMAP.md) names its edition. [ADR-0030](docs/adr/0030-community-and-enterprise-editions.md) records the decision.

## Licence

Copyright (c) 2026 Dewiride Technologies Private Limited.

ERP-AI-Pro Community is free software: you can redistribute it and/or modify it under the terms of the GNU Lesser General Public License version 3 as published by the Free Software Foundation (SPDX `LGPL-3.0-only`). It is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See [COPYING.LESSER](COPYING.LESSER) and [COPYING](COPYING) for the licence texts.

Contributions are accepted under the contributor licence agreement described in [docs/cla/sign-cla.md](docs/cla/sign-cla.md).

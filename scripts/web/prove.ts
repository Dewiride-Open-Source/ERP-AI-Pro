import { spawnSync } from "node:child_process";
import { dirname, join, resolve } from "node:path";
import { parseArgs } from "node:util";
import { fileURLToPath } from "node:url";

const repoRoot = resolve(dirname(fileURLToPath(import.meta.url)), "..", "..");
const backend = join(repoRoot, "backend");
const frontend = join(repoRoot, "frontend");
const isWindows = process.platform === "win32";
const backendTestVariables = ["ERP_TEST_SQL_CONNECTION", "ERP_TEST_BLOB_EMULATOR_HOST"];
const notebook = "Dewiride.Erp.Extension.Modules.Samples.Notebook.IntegrationTests";

const usage = `Usage: node scripts/web/prove.ts [--e2e]

Builds the web app of two source folders, frontend/tests/extension: the OpenAPI document of the program that has its module, the client of
that document, which must match it, and the app composed of both folders. --e2e also runs its specs on Chromium, against servers
Playwright starts.`;

type Step = { name: string; cwd: string; command: string; args: string[]; env?: Record<string, string>; shell?: boolean };

const { values } = parseArgs({ options: { e2e: { type: "boolean", default: false }, help: { type: "boolean", default: false } } });
if (values.help) {
  console.log(usage);
  process.exit(0);
}

const missing = backendTestVariables.filter((name) => !process.env[name]);
if (missing.length > 0) {
  console.error(`✖ ${missing.join(" and ")} must be set: the program that writes the OpenAPI document starts against SQL Server and Azurite.`);
  process.exit(1);
}

const client = ["--document", "backend/artifacts/openapi/extension.json", "--package", "frontend/tests/extension/api-client"];

const steps: Step[] = [
  {
    name: "OpenAPI document",
    cwd: backend,
    command: "dotnet",
    args: ["test", "--project", `Tests/Extension/Modules/Samples/Notebook/Tests/IntegrationTests/${notebook}/${notebook}.csproj`, "--filter-class", "*ComposedDocumentTests"],
    env: { ERP_OPENAPI_SNAPSHOT: "update" },
    shell: false,
  },
  { name: "API client", cwd: repoRoot, command: "node", args: ["scripts/api-client/generate.ts", ...client], shell: false },
  { name: "API client drift", cwd: repoRoot, command: "node", args: ["scripts/api-client/drift.ts", ...client], shell: false },
  { name: "web app", cwd: frontend, command: "pnpm", args: ["--filter", "@dewiride/erp-web-extension", "build"] },
];

if (values.e2e) {
  steps.push(
    {
      name: "end-to-end API host",
      cwd: backend,
      command: "dotnet",
      args: ["build", "Tests/Extension/Tests/EndToEnd/Dewiride.Erp.Extension.Testing.EndToEndHost"],
      shell: false,
    },
    { name: "specs", cwd: frontend, command: "pnpm", args: ["--filter", "@dewiride/erp-e2e", "exec", "playwright", "test", "--config", "playwright.extension.config.ts"] },
  );
}

for (const { name, cwd, command, args, env, shell } of steps) {
  console.log(`\n▶ ${name}`);
  const started = performance.now();
  const { status } = spawnSync(command, args, { cwd, stdio: "inherit", shell: shell ?? isWindows, env: { ...process.env, ...env } });
  const seconds = ((performance.now() - started) / 1000).toFixed(1);
  if (status !== 0) {
    console.error(`✖ ${name} (${seconds}s)`);
    process.exit(1);
  }
  console.log(`✔ ${name} (${seconds}s)`);
}

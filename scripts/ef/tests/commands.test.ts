import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { mkdtempSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { dirname, join, resolve } from "node:path";
import { test } from "node:test";
import { fileURLToPath } from "node:url";

import { addArguments, connectionEnvironment, pendingArguments, scriptArguments, startupProject, updateArguments } from "../lib/commands.ts";
import type { DbContextEntry } from "../lib/contexts.ts";

const cli = resolve(dirname(fileURLToPath(import.meta.url)), "..", "ef.ts");

const listContexts = (...args: string[]) => spawnSync(process.execPath, [cli, "list", ...args], { encoding: "utf8" });

const sales: DbContextEntry = {
  key: "finance-sales",
  contextName: "SalesDbContext",
  fullName: "Dewiride.Erp.Modules.Finance.Sales.Persistence.SalesDbContext",
  project: "Modules/Finance/Sales/Module/Dewiride.Erp.Modules.Finance.Sales",
};

const target = [
  "--context",
  "Dewiride.Erp.Modules.Finance.Sales.Persistence.SalesDbContext",
  "--project",
  "Modules/Finance/Sales/Module/Dewiride.Erp.Modules.Finance.Sales",
  "--startup-project",
  startupProject,
];

test("add writes the migration into the context project's Persistence/Migrations folder", () => {
  assert.deepEqual(addArguments(sales, "AddInvoices"), ["ef", "migrations", "add", "AddInvoices", ...target, "--output-dir", "Persistence/Migrations"]);
});

test("update targets the context through the API host and passes the optional migration and build switches", () => {
  assert.deepEqual(updateArguments(sales), ["ef", "database", "update", ...target]);
  assert.deepEqual(updateArguments(sales, { migration: "AddInvoices", noBuild: true, configuration: "Release" }), [
    "ef",
    "database",
    "update",
    "AddInvoices",
    ...target,
    "--no-build",
    "--configuration",
    "Release",
  ]);
});

test("a connection string reaches dotnet ef through the environment the design-time host reads, never through an argument", () => {
  assert.deepEqual(connectionEnvironment("Server=db;Password=secret"), { Erp__Platform__Database__ConnectionString: "Server=db;Password=secret" });
  assert.deepEqual(connectionEnvironment(undefined), {});
  assert.ok(!updateArguments(sales).includes("--connection"));
});

test("pending checks the model against the last migration", () => {
  assert.deepEqual(pendingArguments(sales, { noBuild: true }), ["ef", "migrations", "has-pending-model-changes", ...target, "--no-build"]);
});

test("script writes the SQL between two migrations, starting from the empty database when only the end is given", () => {
  assert.deepEqual(scriptArguments(sales), ["ef", "migrations", "script", ...target]);
  assert.deepEqual(scriptArguments(sales, { to: "AddInvoices" }), ["ef", "migrations", "script", "0", "AddInvoices", ...target]);
  assert.deepEqual(scriptArguments(sales, { from: "Initial", to: "AddInvoices", idempotent: true, output: "out.sql" }), [
    "ef",
    "migrations",
    "script",
    "Initial",
    "AddInvoices",
    ...target,
    "--idempotent",
    "--output",
    "out.sql",
  ]);
});

test("the contexts of another source tree are built by that tree's own API program", () => {
  const own = { startupProject: "Hosts/Api/Acme.Erp.Host.Api" };
  for (const args of [addArguments(sales, "AddInvoices", own), updateArguments(sales, own), pendingArguments(sales, own), scriptArguments(sales, own)]) {
    assert.equal(args[args.indexOf("--startup-project") + 1], "Hosts/Api/Acme.Erp.Host.Api");
    assert.ok(!args.includes(startupProject));
  }
});

test("the Community's API host is the startup project unless a tree names its own", () => {
  assert.equal(startupProject, "Hosts/Api/Dewiride.Erp.Host.Api");
});

test("the command line takes a source tree only together with its API program", () => {
  for (const alone of ["--tree", "--startup-project"]) {
    const { status, stderr } = listContexts(alone, "Hosts/Api/Acme.Erp.Host.Api");
    assert.equal(status, 1, alone);
    assert.match(stderr, /--tree and --startup-project go together/, alone);
  }
});

test("the command line refuses a source tree that holds no DbContext", (t) => {
  const tree = mkdtempSync(join(tmpdir(), "erp-ef-tree-"));
  t.after(() => rmSync(tree, { recursive: true, force: true }));

  const { status, stderr } = listContexts("--tree", tree, "--startup-project", "Hosts/Api/Acme.Erp.Host.Api");

  assert.equal(status, 1);
  assert.match(stderr, /no DbContext was found/);
});

import { spawnSync } from "node:child_process";
import { resolve } from "node:path";
import { parseArgs } from "node:util";

import { addArguments, connectionEnvironment, pendingArguments, scriptArguments, updateArguments } from "./lib/commands.ts";
import { backendRoot, type DbContextEntry, discoverContexts } from "./lib/contexts.ts";

const usage = `Usage: node scripts/ef/ef.ts <command> [options]

Commands:
  list                                   list every discovered DbContext and its key
  add <Name> --context <key>             add a migration to Persistence/Migrations of the context's project
  update --context <key> | --all         apply migrations (optionally up to [--migration <Name>])
  pending --context <key> | --all        fail when the model has changes no migration captures
  script --context <key>                 write the SQL of [--from <A>] [--to <B>] [--idempotent] [--output <file>]

Keys: <domain>-<module> in kebab case for a module's context (identity-users), the class name without DbContext for a
building block's (jobs).

Options: --no-build, --configuration <Debug|Release>, --connection <string> (update only; passed to dotnet ef through the environment).

Modules kept in a source tree of their own: --tree <folder that holds their Modules/> --startup-project <their API program, relative
to that folder>. Every command then works on the contexts of that tree.`;

const { positionals, values } = parseArgs({
  allowPositionals: true,
  options: {
    context: { type: "string" },
    all: { type: "boolean", default: false },
    "no-build": { type: "boolean", default: false },
    configuration: { type: "string" },
    connection: { type: "string" },
    migration: { type: "string" },
    from: { type: "string" },
    to: { type: "string" },
    idempotent: { type: "boolean", default: false },
    output: { type: "string" },
    tree: { type: "string" },
    "startup-project": { type: "string" },
    help: { type: "boolean", default: false },
  },
});

const [command, name] = positionals;
if (values.help || !command) {
  console.log(usage);
  process.exit(values.help ? 0 : 64);
}

if ((values.tree === undefined) !== (values["startup-project"] === undefined)) {
  fail("--tree and --startup-project go together: the contexts of a source tree of their own are built by the API program that composes them.");
}

const tree = values.tree === undefined ? backendRoot : resolve(values.tree);
const startupProject = values["startup-project"];
const contexts = discoverContexts(tree);
if (contexts.length === 0) fail(`no DbContext was found in the Persistence folders under ${tree}.`);
const build = { startupProject, noBuild: values["no-build"], configuration: values.configuration };

switch (command) {
  case "list":
    for (const context of contexts) console.log(`${context.key.padEnd(24)} ${context.contextName.padEnd(28)} ${context.project}`);
    break;
  case "add":
    if (!name) fail("add needs a migration name, for example: node scripts/ef/ef.ts add AddInvoices --context finance-sales");
    run(addArguments(single(), name, { startupProject }));
    break;
  case "update":
    for (const context of selected()) run(updateArguments(context, { ...build, migration: values.migration }), connectionEnvironment(values.connection));
    break;
  case "pending": {
    const failed = selected().filter((context) => !succeeds(pendingArguments(context, build)));
    if (failed.length > 0) fail(`pending model changes or errors in: ${failed.map((context) => context.key).join(", ")}. Add a migration with the add command.`);
    break;
  }
  case "script":
    run(scriptArguments(single(), { ...build, from: values.from, to: values.to, idempotent: values.idempotent, output: values.output ? resolve(values.output) : undefined }));
    break;
  default:
    fail(`unknown command "${command}".\n\n${usage}`);
}

function single(): DbContextEntry {
  if (values.all) fail(`${command} works on one context; pass --context <key>.`);
  return find(values.context);
}

function selected(): DbContextEntry[] {
  if (values.all && values.context) fail("pass either --context <key> or --all, not both.");
  return values.all ? contexts : [find(values.context)];
}

function find(key: string | undefined): DbContextEntry {
  if (!key) fail(`pass --context <key>; the keys are: ${contexts.map((context) => context.key).join(", ")}.`);
  const context = contexts.find((candidate) => candidate.key === key);
  if (!context) fail(`no DbContext has the key "${key}"; the keys are: ${contexts.map((candidate) => candidate.key).join(", ")}.`);
  return context;
}

function run(args: string[], environment: Record<string, string> = {}): void {
  if (!succeeds(args, environment)) fail(`dotnet ${args.slice(0, 3).join(" ")} failed.`);
}

function succeeds(args: string[], environment: Record<string, string> = {}): boolean {
  console.log(`▶ dotnet ${args.join(" ")}`);
  return spawnSync("dotnet", args, { cwd: tree, stdio: "inherit", env: { ...process.env, ...environment } }).status === 0;
}

function fail(message: string): never {
  console.error(`ef: ${message}`);
  process.exit(1);
}

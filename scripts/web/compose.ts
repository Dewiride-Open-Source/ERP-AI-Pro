import { copyFileSync, existsSync, mkdirSync, readdirSync, readFileSync, rmdirSync, rmSync, statSync, writeFileSync } from "node:fs";
import { dirname, join, posix, relative, resolve, sep } from "node:path";
import { parseArgs } from "node:util";
import { fileURLToPath } from "node:url";

import { compose, fold, type SourceFolder } from "./lib/composition.ts";

const usage = `Usage: node scripts/web/compose.ts [<app folder>]

Writes into the folder of a web app of its own (the current folder unless one is named) what Next.js reads from one folder alone: the
routes and entry files of the Community's source folder and of the app's own src/, and the Community's public files. It lists them in
.composed.json, so the next run removes them first. The app's .gitignore names all of them.`;

const { positionals, values } = parseArgs({ allowPositionals: true, options: { help: { type: "boolean", default: false } } });
if (values.help || positionals.length > 1) {
  console.log(usage);
  process.exit(values.help ? 0 : 64);
}

const community = join(resolve(dirname(fileURLToPath(import.meta.url)), "..", ".."), "frontend", "apps", "web");
const app = resolve(positionals[0] ?? ".");
const record = join(app, ".composed.json");
const sources: Readonly<Record<SourceFolder, string>> = { community: join(community, "src"), own: join(app, "src") };

if (!existsSync(sources.own)) fail([`${sources.own} does not exist: a web app of its own keeps its source files in src/`]);

const { files, problems } = compose(filesUnder(sources.community), filesUnder(sources.own));
if (problems.length > 0) fail(problems);

const written = [
  ...files.map(({ from, path }) => ({ from: join(sources[from], path), to: path })),
  ...filesUnder(join(community, "public")).map((path) => ({ from: join(community, "public", path), to: `public/${path}` })),
];

const previous = writtenLastTime();
const writtenBefore = new Set(previous.map(fold));
const foreign = [...new Set(written.map(({ to }) => to.split("/")[0] ?? to))].flatMap(filesAt).filter((path) => !writtenBefore.has(fold(path)));
if (foreign.length > 0) {
  const places = "It alone writes app/, public/, proxy.ts and the instrumentation here: keep pages and code in src/";
  fail(foreign.map((path) => `${join(app, path)} is not a file this command wrote. ${places}`));
}

for (const path of previous) rmSync(join(app, path), { force: true });
for (const folder of new Set(previous.map((path) => posix.dirname(path)))) removeEmpty(folder);
writeFileSync(record, `${JSON.stringify(written.map(({ to }) => to), null, 2)}\n`);
for (const { from, to } of written) {
  const target = join(app, to);
  mkdirSync(dirname(target), { recursive: true });
  copyFileSync(from, target);
}

console.log(`web app composed: ${written.length} files written to ${app}`);

function writtenLastTime(): string[] {
  try {
    return JSON.parse(readFileSync(record, "utf8")) as string[];
  } catch (error) {
    if ((error as NodeJS.ErrnoException).code === "ENOENT") return [];
    throw error;
  }
}

function filesUnder(folder: string): string[] {
  return readdirSync(folder, { recursive: true, withFileTypes: true })
    .filter((entry) => entry.isFile())
    .map((entry) => relative(folder, join(entry.parentPath, entry.name)).split(sep).join(posix.sep))
    .sort();
}

function filesAt(name: string): string[] {
  const found = statSync(join(app, name), { throwIfNoEntry: false });
  if (found === undefined) return [];
  return found.isDirectory() ? filesUnder(join(app, name)).map((path) => `${name}/${path}`) : [name];
}

function removeEmpty(folder: string): void {
  if (folder === "." || !existsSync(join(app, folder)) || readdirSync(join(app, folder)).length > 0) return;
  rmdirSync(join(app, folder));
  removeEmpty(posix.dirname(folder));
}

function fail(reasons: readonly string[]): never {
  for (const reason of reasons) console.error(`✖ ${reason}`);
  process.exit(1);
}

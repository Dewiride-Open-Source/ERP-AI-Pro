import { resolve } from "node:path";

import { toRepoPath } from "./lib/walk.ts";
import { importViolations } from "./lib/web-imports.ts";
import { readWebSource, webSourceRoot } from "./lib/web-source.ts";
import { structureViolations } from "./lib/web-structure.ts";

const usage = `Usage: node scripts/checks/feature-boundaries.ts [<source folder>]

Checks the structure and the imports of a web app's source folder: the Community's, or the one named, such as the src/ of a web app that
adds modules to it.`;

const [folder, ...more] = process.argv.slice(2);
if (more.length > 0 || folder?.startsWith("-")) {
  console.log(usage);
  process.exit(folder === "--help" ? 0 : 64);
}

const sourceRoot = folder === undefined ? webSourceRoot : resolve(folder);
const root = toRepoPath(sourceRoot);
const files = readWebSource(sourceRoot);
if (files.length === 0) {
  console.error(`✖ ${root} holds no source file, so nothing was checked`);
  process.exit(1);
}

const violations = [...structureViolations(files), ...importViolations(files)];
if (violations.length > 0) {
  console.error("Frontend structure and import-boundary violations (rules in docs/architecture/dependency-rules.md):");
  for (const { path, rule, message } of violations) console.error(`  ${root}/${path}: ${rule} ${message}`);
  process.exit(1);
}

console.log(`frontend structure and import boundaries ok: ${files.length} files under ${root}`);

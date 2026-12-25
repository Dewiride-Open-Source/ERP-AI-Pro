import { readFileSync } from "node:fs";
import { resolve } from "node:path";
import { parseArgs } from "node:util";

import { isScanned, policyFindings } from "./lib/comment-policy.ts";
import { repoRoot, sourceFolders, toRepoPath, walk } from "./lib/walk.ts";

const { values } = parseArgs({ options: { root: { type: "string", default: repoRoot } } });
const root = resolve(values.root);
const efMigrationFile = /\/Migrations\/(\d{14}_[^/]*|[^/]*ModelSnapshot)\.cs$/;
const generatedPaths = ["/components/ui/", "/api-client/src/generated/"];

const findings: string[] = [];

for (const folder of sourceFolders(root, ["backend", "frontend", "scripts", "infra", ".github"])) {
  for (const file of walk(folder, () => true)) {
    const repoPath = toRepoPath(file, root);
    if (!isScanned(repoPath)) continue;
    if (efMigrationFile.test(repoPath) || generatedPaths.some((path) => repoPath.includes(path))) continue;
    for (const { line, text, reason } of policyFindings(repoPath, readFileSync(file, "utf8"))) findings.push(`${repoPath}:${line}: ${reason} — ${text.trim()}`);
  }
}

if (findings.length > 0) {
  console.error("Comment policy violations:");
  for (const finding of findings) console.error(`  ${finding}`);
  process.exit(1);
}

console.log("comment policy ok");

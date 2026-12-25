import { mkdtempSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { join, posix, relative, sep } from "node:path";
import { parseArgs } from "node:util";

import { clientOf, compareTrees, fail, generate, isCommunityClient, packageRoot, readTree, readWrappers, repoRoot } from "./lib/kiota.ts";

const usage = `Usage: node scripts/api-client/drift.ts
       node scripts/api-client/drift.ts --document <OpenAPI document> --package <folder>

Fails when the committed client differs from what its document generates: the Community's from docs/openapi/erp.json, or the package
that generate.ts wrote into another folder from the document of a program that composes more modules, its manifests and own files included.`;

const { values } = parseArgs({
  options: {
    document: { type: "string" },
    package: { type: "string" },
    help: { type: "boolean", default: false },
  },
});

if (values.help) {
  console.log(usage);
  process.exit(0);
}

const client = clientOf(values.document, values.package);
const command = `node scripts/api-client/generate.ts${isCommunityClient(client) ? "" : ` --document ${values.document} --package ${values.package}`}`;
const workspace = mkdtempSync(join(tmpdir(), "erp-api-client-"));

try {
  const first = join(workspace, "first");
  const second = join(workspace, "second");
  generate(first, client.document);
  generate(second, client.document);

  const firstTree = readTree(first);
  const nondeterministic = compareTrees(firstTree, readTree(second));
  if (nondeterministic.length > 0) {
    report("kiota produced different output from the same document on two runs (microsoft/kiota#7997); the committed client cannot be checked:", nondeterministic);
  }

  const drift = [
    ...compareTrees(firstTree, readTree(join(client.package, "src", "generated"))).map((difference) => `src/generated/${difference}`),
    ...compareTrees(readWrappers(packageRoot), readWrappers(client.package)),
  ];
  if (drift.length > 0) {
    report(`${pathOf(client.package)} differs from what ${pathOf(client.document)} generates. Run '${command}' and commit the result:`, drift);
  }

  console.log(`api client ok: ${firstTree.size} generated files match ${pathOf(client.document)}`);
} finally {
  rmSync(workspace, { recursive: true, force: true });
}

function pathOf(path: string): string {
  return relative(repoRoot, path).split(sep).join(posix.sep);
}

function report(heading: string, differences: string[]): never {
  console.error(heading);
  for (const difference of differences) console.error(`  ${difference}`);
  rmSync(workspace, { recursive: true, force: true });
  fail(`${differences.length} generated file(s) differ`);
}

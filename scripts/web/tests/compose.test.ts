import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { existsSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { dirname, join, resolve } from "node:path";
import { afterEach, beforeEach, test } from "node:test";
import { fileURLToPath } from "node:url";

const command = resolve(dirname(fileURLToPath(import.meta.url)), "..", "compose.ts");
const community = resolve(dirname(command), "..", "..", "frontend", "apps", "web");
const page = "app/(app)/samples/notebook/page.tsx";

let app = "";

beforeEach(() => {
  app = mkdtempSync(join(tmpdir(), "erp-web-compose-"));
});

afterEach(() => {
  rmSync(app, { recursive: true, force: true });
});

const read = (path: string) => readFileSync(join(app, path), "utf8");

const write = (path: string, content: string) => {
  mkdirSync(dirname(join(app, path)), { recursive: true });
  writeFileSync(join(app, path), content);
};

const run = () => {
  const { status, stderr } = spawnSync("node", [command, app], { encoding: "utf8" });
  return { status, stderr };
};

test("compose_AppWithAPageOfItsOwn_WritesTheRoutesOfBothFoldersAndLeavesTheRestInPlace", () => {
  write("src/features/registry.ts", "export const navigation = [];\n");
  write(`src/${page}`, "export default function NotebookPage() {}\n");

  assert.deepEqual(run(), { status: 0, stderr: "" });

  assert.equal(read(page), "export default function NotebookPage() {}\n");
  for (const path of ["app/layout.tsx", "app/(app)/page.tsx", "proxy.ts", "instrumentation.ts"]) {
    assert.equal(read(path), readFileSync(join(community, "src", path), "utf8"), path);
  }
  for (const folder of ["features", "shared"]) assert.equal(existsSync(join(app, folder)), false, folder);
});

test("compose_PageRemovedSinceTheLastRun_IsRemovedWithItsFolder", () => {
  write("src/features/registry.ts", "export const navigation = [];\n");
  write(`src/${page}`, "export default function NotebookPage() {}\n");
  run();
  rmSync(join(app, "src", page));

  assert.deepEqual(run(), { status: 0, stderr: "" });

  assert.equal(existsSync(join(app, "app/(app)/samples")), false);
  assert.equal(existsSync(join(app, "app/layout.tsx")), true);
});

test("compose_FileItDidNotWrite_IsRefusedAndKept", () => {
  write("src/features/registry.ts", "export const navigation = [];\n");
  write("proxy.ts", "export const mine = true;\n");

  const { status, stderr } = run();

  assert.equal(status, 1);
  assert.match(stderr, /proxy\.ts holds files this command did not write; keep yours in src\//);
  assert.equal(read("proxy.ts"), "export const mine = true;\n");
  assert.equal(existsSync(join(app, "app")), false);
});

test("compose_AppWithoutASourceFolder_IsRefused", () => {
  const { status, stderr } = run();

  assert.equal(status, 1);
  assert.match(stderr, /src does not exist/);
});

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
const record = ".composed.json";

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

const composeAnApp = () => {
  write("src/features/registry.ts", "export const navigation = [];\n");
  write(`src/${page}`, "export default function NotebookPage() {}\n");
  assert.deepEqual(run(), { status: 0, stderr: "" });
};

const composedFiles = () => {
  const listed = read(record);
  return { listed, contents: (JSON.parse(listed) as string[]).map(read) };
};

test("compose_AppWithAPageOfItsOwn_WritesTheRoutesOfBothFoldersAndLeavesTheRestInPlace", () => {
  composeAnApp();

  assert.equal(read(page), "export default function NotebookPage() {}\n");
  for (const path of ["app/layout.tsx", "app/(app)/page.tsx", "proxy.ts", "instrumentation.ts"]) {
    assert.equal(read(path), readFileSync(join(community, "src", path), "utf8"), path);
  }
  assert.equal(read("public/robots.txt"), readFileSync(join(community, "public", "robots.txt"), "utf8"));
  for (const folder of ["features", "shared"]) assert.equal(existsSync(join(app, folder)), false, folder);
});

test("compose_PageRemovedSinceTheLastRun_IsRemovedWithItsFolder", () => {
  composeAnApp();
  rmSync(join(app, "src", page));

  assert.deepEqual(run(), { status: 0, stderr: "" });

  assert.equal(existsSync(join(app, "app/(app)/samples")), false);
  assert.equal(existsSync(join(app, "app/layout.tsx")), true);
});

test("compose_PageInACommunityFolderOfAnotherCase_IsComposedAgain", () => {
  write("src/app/(app)/Clients/visits/page.tsx", "export default function VisitsPage() {}\n");
  composeAnApp();

  assert.deepEqual(run(), { status: 0, stderr: "" });
  assert.equal(read("app/(app)/Clients/visits/page.tsx"), "export default function VisitsPage() {}\n");
});

test("compose_FileItDidNotWrite_IsRefusedAndKept", () => {
  write("src/features/registry.ts", "export const navigation = [];\n");
  write("proxy.ts", "export const mine = true;\n");

  const { status, stderr } = run();

  assert.equal(status, 1);
  assert.match(stderr, /proxy\.ts is not a file this command wrote\..*: keep pages and code in src\//);
  assert.equal(read("proxy.ts"), "export const mine = true;\n");
  assert.equal(existsSync(join(app, "app")), false);
});

test("compose_ComposedAppWithAFileItDidNotWrite_IsRefusedAndLeftAsItIs", () => {
  composeAnApp();
  const before = composedFiles();
  write("public/logo.svg", "<svg />\n");

  const { status, stderr } = run();

  assert.equal(status, 1);
  assert.match(stderr, /public.logo\.svg is not a file this command wrote/);
  assert.equal(read("public/logo.svg"), "<svg />\n");
  assert.deepEqual(composedFiles(), before);
});

test("compose_ComposedAppWhoseSourceFolderTakesACommunityPath_IsRefusedAndLeftAsItIs", () => {
  composeAnApp();
  const before = composedFiles();
  write("src/shared/layout/app-shell.tsx", "export function AppShell() {}\n");

  const { status, stderr } = run();

  assert.equal(status, 1);
  assert.match(stderr, /src\/shared\/layout\/app-shell\.tsx is a file of the Community/);
  assert.deepEqual(composedFiles(), before);
});

test("compose_AppWithoutASourceFolder_IsRefused", () => {
  const { status, stderr } = run();

  assert.equal(status, 1);
  assert.match(stderr, /src does not exist/);
});

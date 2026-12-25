import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { dirname, join } from "node:path";
import { afterEach, beforeEach, test } from "node:test";

const hooks = new URL("./resolve-source-alias.mjs", import.meta.url).href;
const twoFolders = JSON.stringify({ compilerOptions: { paths: { "@/*": ["./own/*", "./shared/*"] } } });

let folder = "";

const write = (path, content) => {
  mkdirSync(dirname(join(folder, path)), { recursive: true });
  writeFileSync(join(folder, path), content);
};

const run = (source) =>
  spawnSync(process.execPath, ["--import", hooks, "--input-type=module", "--eval", source], {
    cwd: folder,
    encoding: "utf8",
  });

beforeEach(() => {
  folder = mkdtempSync(join(tmpdir(), "erp-source-alias-"));
});

afterEach(() => rmSync(folder, { recursive: true, force: true }));

test("resolve_TwoSourceFolders_TakesTheFirstThatHoldsTheFile", () => {
  write("tsconfig.json", twoFolders);
  write("own/names/both.ts", 'export const both: string = "own";');
  write("shared/names/both.ts", 'export const both: string = "shared";');
  write("own/names/first.ts", 'export const first: string = "own";');
  write("shared/lists/index.ts", 'export const lists: string = "shared";');

  const { stdout, stderr } = run(`
    import { both } from "@/names/both";
    import { first } from "@/names/first.ts";
    import { lists } from "@/lists";
    console.log(both, first, lists);
  `);

  assert.equal(stdout, "own own shared\n", stderr);
});

test("resolve_FileOfNoSourceFolder_IsReportedAsMissing", () => {
  write("tsconfig.json", twoFolders);

  const { status, stderr } = run('import "@/names/absent";');

  assert.equal(status, 1);
  assert.match(stderr, /ERR_MODULE_NOT_FOUND.*Cannot find package '@\/names'/);
});

test("resolve_ConfigurationThatIsNotPlainJson_IsRefusedByName", () => {
  write(
    "tsconfig.json",
    `{ // the paths of the app
    "compilerOptions": { "paths": { "@/*": ["./own/*"] } } }`,
  );

  const { status, stderr } = run("");

  assert.equal(status, 1);
  assert.match(stderr, /tsconfig\.json has to be plain JSON/);
});

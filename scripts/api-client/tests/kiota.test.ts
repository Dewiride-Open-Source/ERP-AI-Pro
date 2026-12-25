import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { test } from "node:test";

import {
  compareTrees,
  copyWrappers,
  documentPath,
  generateArguments,
  generatedRoot,
  lockFileName,
  logFileName,
  normalise,
  packageRoot,
  readTree,
  readWrappers,
  repoRoot,
} from "../lib/kiota.ts";

const value = (args: string[], option: string) => args[args.indexOf(option) + 1];

test("the generator writes a TypeScript client named ErpApiClient from the committed document", () => {
  const args = generateArguments("out");

  assert.deepEqual(args.slice(0, 2), ["kiota", "generate"]);
  assert.equal(value(args, "--language"), "typescript");
  assert.equal(value(args, "--openapi"), documentPath);
  assert.equal(value(args, "--class-name"), "ErpApiClient");
  assert.equal(value(args, "--output"), "out");
  assert.equal(documentPath, join(repoRoot, "docs", "openapi", "erp.json"));
  assert.equal(generatedRoot, join(repoRoot, "frontend", "packages", "api-client", "src", "generated"));
});

test("every run starts from an empty folder and drops the backward-compatible surface", () => {
  const args = generateArguments("out");

  assert.ok(args.includes("--clean-output"));
  assert.ok(args.includes("--exclude-backward-compatible"));
});

test("only JSON is serialised, and the serializer names never start a token with @", () => {
  const args = generateArguments("out");

  assert.equal(value(args, "--structured-mime-types"), "application/json");
  assert.ok(args.includes("--serializer=@microsoft/kiota-serialization-json.JsonSerializationWriterFactory"));
  assert.ok(args.includes("--deserializer=@microsoft/kiota-serialization-json.JsonParseNodeFactory"));
  assert.ok(args.every((arg) => !arg.startsWith("@")));
});

test("the missing server entry is accepted because the web app sets the base URL itself", () => {
  const args = generateArguments("out");

  assert.equal(value(args, "--disable-validation-rules"), "NoServerEntry");
});

test("a document path can be supplied for a run against another description", () => {
  assert.equal(value(generateArguments("out", "other.json"), "--openapi"), "other.json");
});

test("the package of another document holds the Community's manifests and modules, without its generated client", () => {
  const target = mkdtempSync(join(tmpdir(), "erp-api-client-test-"));
  try {
    copyWrappers(target);

    const copied = readTree(target);

    assert.deepEqual([...copied.keys()], ["package.json", "src/connection.ts", "src/dates.ts", "src/index.ts", "tsconfig.build.json", "tsconfig.json"]);
    for (const path of copied.keys()) assert.equal(readFileSync(join(target, path), "utf8"), readFileSync(join(packageRoot, path), "utf8"), path);
  } finally {
    rmSync(target, { recursive: true, force: true });
  }
});

test("a manifest or a module of that package that was edited, added or removed by hand is a difference, its generated client and installed packages aside", () => {
  const target = mkdtempSync(join(tmpdir(), "erp-api-client-test-"));
  try {
    copyWrappers(target);
    for (const folder of ["src/generated", "node_modules", "dist"]) {
      mkdirSync(join(target, folder), { recursive: true });
      writeFileSync(join(target, folder, "index.ts"), "export {};\n");
    }
    assert.deepEqual(compareTrees(readWrappers(packageRoot), readWrappers(target)), []);

    writeFileSync(join(target, "package.json"), "{}\n");
    writeFileSync(join(target, "src", "extra.ts"), "export {};\n");
    rmSync(join(target, "src", "dates.ts"));

    assert.deepEqual(compareTrees(readWrappers(packageRoot), readWrappers(target)), ["package.json: content differs", "src/dates.ts: missing", "src/extra.ts: unexpected"]);
  } finally {
    rmSync(target, { recursive: true, force: true });
  }
});

test("the licence another source tree states in that package stays when the package is written again, and is no difference", () => {
  const target = mkdtempSync(join(tmpdir(), "erp-api-client-test-"));
  const manifest = join(target, "package.json");
  const communitys = JSON.parse(readFileSync(join(packageRoot, "package.json"), "utf8")) as object;
  try {
    writeFileSync(manifest, JSON.stringify({ license: "Apache-2.0", dependencies: { left: "1.0.0" } }));

    copyWrappers(target);

    assert.deepEqual(JSON.parse(readFileSync(manifest, "utf8")), { ...communitys, license: "Apache-2.0" });
    assert.deepEqual(compareTrees(readWrappers(packageRoot), readWrappers(target)), []);
  } finally {
    rmSync(target, { recursive: true, force: true });
  }
});

test("identical trees have no differences", () => {
  const tree = new Map([["a.ts", "x"], ["b/c.ts", "y"]]);

  assert.deepEqual(compareTrees(tree, new Map(tree)), []);
});

test("missing, unexpected and changed files are each reported by path", () => {
  const expected = new Map([["a.ts", "x"], ["b.ts", "y"], ["c.ts", "z"]]);
  const actual = new Map([["a.ts", "x"], ["b.ts", "changed"], ["d.ts", "new"]]);

  assert.deepEqual(compareTrees(expected, actual), ["b.ts: content differs", "c.ts: missing", "d.ts: unexpected"]);
});

test("the lock file is compared without the folder-relative document location", () => {
  const lock = (location: string) => JSON.stringify({ descriptionHash: "AB", descriptionLocation: location, kiotaVersion: "1.35.0" }, null, 2);

  assert.equal(normalise(lockFileName, lock("../../docs/openapi/erp.json")), normalise(lockFileName, lock("../../../other/erp.json")));
  assert.notEqual(
    normalise(lockFileName, JSON.stringify({ descriptionHash: "AB" })),
    normalise(lockFileName, JSON.stringify({ descriptionHash: "CD" })),
  );
});

test("files other than the lock file and the manifest are compared exactly", () => {
  assert.equal(normalise("models/index.ts", "export {};\n"), "export {};\n");
});

test("a tree is read with posix paths and LF endings and without the kiota log", () => {
  const root = mkdtempSync(join(tmpdir(), "erp-api-client-test-"));
  try {
    mkdirSync(join(root, "models"));
    writeFileSync(join(root, "models", "index.ts"), "line one\r\nline two\r\n");
    writeFileSync(join(root, logFileName), "Information: C:\\machine\\specific\\path");
    writeFileSync(join(root, "erpApiClient.ts"), "export {};\n");

    const tree = readTree(root);

    assert.deepEqual([...tree.keys()], ["erpApiClient.ts", "models/index.ts"]);
    assert.equal(tree.get("models/index.ts"), "line one\nline two\n");
  } finally {
    rmSync(root, { recursive: true, force: true });
  }
});

test("a folder that does not exist reads as an empty tree", () => {
  assert.equal(readTree(join(tmpdir(), "erp-api-client-absent-folder")).size, 0);
});

const run = (command: string, ...args: string[]) =>
  spawnSync(process.execPath, [join(repoRoot, "scripts", "api-client", command), ...args], { encoding: "utf8" });

test("both commands take the document of another program only together with the folder of its client", () => {
  const absent = join(tmpdir(), "erp-api-client-absent-folder");
  for (const command of ["generate.ts", "drift.ts"]) {
    for (const alone of ["--document", "--package"]) {
      const { status, stderr } = run(command, alone, absent);
      assert.equal(status, 1, `${command} ${alone}`);
      assert.match(stderr, /--document and --package go together/, `${command} ${alone}`);
    }
  }
});

test("neither command takes the Community's client for that of another program's document", () => {
  for (const command of ["generate.ts", "drift.ts"]) {
    const { status, stderr } = run(command, "--document", join(tmpdir(), "erp-api-client-absent-document.json"), "--package", packageRoot);

    assert.equal(status, 1, command);
    assert.match(stderr, /holds the Community's client/, command);
  }
});

import assert from "node:assert/strict";
import { test } from "node:test";

import { compose, registryPath } from "../lib/composition.ts";

const community = [
  "app/(app)/clients/core/clients/page.tsx",
  "app/layout.tsx",
  "features/clients/_shared/client-name.ts",
  "features/clients/core/index.ts",
  registryPath,
  "instrumentation.ts",
  "proxy.ts",
  "shared/layout/app-shell.tsx",
  "shared/lists/index.ts",
];

const problemsOf = (...own: string[]) => compose(community, [registryPath, ...own]).problems;

const assertTaken = (...own: string[]) =>
  assert.deepEqual(
    problemsOf(...own),
    own.map((path) => `src/${path} is a file of the Community: give yours a path of its own`),
  );

test("compose_TwoSourceFolders_TakesTheRoutesAndEntryFilesOfBothAlone", () => {
  const { files, problems } = compose(community, ["app/(app)/samples/notebook/page.tsx", registryPath, "features/samples/notebook/index.ts"]);

  assert.deepEqual(problems, []);
  assert.deepEqual(files, [
    { from: "community", path: "app/(app)/clients/core/clients/page.tsx" },
    { from: "community", path: "app/layout.tsx" },
    { from: "community", path: "instrumentation.ts" },
    { from: "community", path: "proxy.ts" },
    { from: "own", path: "app/(app)/samples/notebook/page.tsx" },
  ]);
});

test("compose_WithoutItsOwnRegistry_IsRefused", () => {
  const { problems } = compose(community, ["features/samples/notebook/index.ts"]);

  assert.equal(problems.length, 1);
  assert.match(problems[0] ?? "", /^src\/features\/registry\.ts is missing/);
});

test("compose_ModuleOfTheCommunity_IsRefusedOnceWhateverItsCase", () => {
  assert.deepEqual(problemsOf("features/Clients/Core/index.ts", "features/Clients/Core/extra/components/extra.tsx"), [
    "src/features/clients/core/ is a module of the Community: give yours a folder of its own",
  ]);
});

test("compose_ModuleOfItsOwnInADomainOfTheCommunity_IsAllowed", () => {
  assert.deepEqual(problemsOf("features/clients/visits/index.ts", "features/clients/_shared/visit-date.ts"), []);
});

test("compose_PathOfACommunityFile_IsRefusedWhateverItsCase", () => {
  assertTaken("app/layout.tsx", "features/clients/_shared/client-name.ts", "proxy.ts", "shared/layout/App-Shell.tsx");
});

test("compose_NameOfACommunityFileWithAnotherEnding_IsRefused", () => {
  assertTaken("features/registry.tsx", "instrumentation.js", "proxy.tsx", "shared/layout/app-shell.ts");
});

test("compose_FolderIndexWhereTheCommunityHasAFileOrTheReverse_IsRefused", () => {
  assertTaken("features/clients/core.ts", "shared/layout/app-shell/index.tsx", "shared/lists/index.ts", "shared/lists.ts");
});

test("compose_FileOfAnotherKindBesideACommunityFile_IsAllowed", () => {
  assert.deepEqual(problemsOf("shared/layout/app-shell.css", "shared/layout/app-shell.test.ts", "shared/layout/index.ts"), []);
});

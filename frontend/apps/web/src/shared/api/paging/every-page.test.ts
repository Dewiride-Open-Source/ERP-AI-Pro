import assert from "node:assert/strict";
import { test } from "node:test";

import { everyPage, type ReadPage } from "./every-page.ts";

function pagesOf(pages: readonly ReadPage<string>[], asked: number[]) {
  return (page: number) => {
    asked.push(page);
    return Promise.resolve(pages[page - 1] ?? {});
  };
}

test("everyPage_SeveralPages_AreReadOnceEachAndJoinedInOrder", async () => {
  const asked: number[] = [];

  const items = await everyPage(
    pagesOf(
      [{ items: ["a", "b"], totalPages: 3 }, { items: ["c", "d"], totalPages: 3 }, { items: ["e"] }],
      asked,
    ),
  );

  assert.deepEqual(items, ["a", "b", "c", "d", "e"]);
  assert.deepEqual(asked, [1, 2, 3]);
});

test("everyPage_AnEmptyListOrAnAnswerWithoutCounts_AsksForNoFurtherPage", async () => {
  for (const page of [{ items: [], totalPages: 0 }, { items: null, totalPages: null }, {}]) {
    const asked: number[] = [];

    assert.deepEqual(await everyPage(pagesOf([page], asked)), []);
    assert.deepEqual(asked, [1]);
  }
});

test("everyPage_APageThatFails_FailsTheWholeRead", async () => {
  await assert.rejects(
    everyPage((page) =>
      page === 1 ? Promise.resolve({ items: ["a"], totalPages: 2 }) : Promise.reject(new Error("refused")),
    ),
    /refused/,
  );
});

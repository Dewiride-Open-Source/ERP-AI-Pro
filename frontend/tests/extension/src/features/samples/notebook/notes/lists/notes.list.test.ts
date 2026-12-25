import assert from "node:assert/strict";
import { test } from "node:test";

import { listApiParameters } from "@/shared/lists/list-api";
import { readListQuery } from "@/shared/lists/list-query";

import { noteNameMaxLength, notesList } from "./notes.list.ts";

test("notesList_NoParameters_ListsTwentyByNameFromAToZ", () => {
  const { query, canonical } = readListQuery({}, notesList);

  assert.equal(canonical, true);
  assert.deepEqual(listApiParameters(query, notesList), {
    page: 1,
    pageSize: 20,
    sort: "name:asc",
    filter: undefined,
  });
});

test("notesList_ANameAndAnotherPage_ReachTheApiAsTheAddressHoldsThem", () => {
  const { query, canonical } = readListQuery({ name: "Read by everyone", page: "2" }, notesList);

  assert.equal(canonical, true);
  assert.deepEqual(listApiParameters(query, notesList), {
    page: 2,
    pageSize: 20,
    sort: "name:asc",
    filter: "name:contains:Read%20by%20everyone",
  });
});

test("notesList_ANameLongerThanTheLimit_IsLeftOutOfTheAddress", () => {
  const { query, canonical } = readListQuery({ name: "x".repeat(noteNameMaxLength + 1) }, notesList);

  assert.equal(canonical, false);
  assert.deepEqual(query.filters, {});
});

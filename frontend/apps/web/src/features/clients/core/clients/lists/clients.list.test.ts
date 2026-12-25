import assert from "node:assert/strict";
import { test } from "node:test";

import { listApiParameters } from "@/shared/lists/list-api";
import { listHref, readListQuery } from "@/shared/lists/list-query";

import { clientSearchMaxLength, clientsList } from "./clients.list.ts";

const basePath = "/clients/core/clients";

test("clientsList_NoParameters_ListsTwentyByNameFromAToZ", () => {
  const { query, canonical } = readListQuery({}, clientsList);

  assert.equal(canonical, true);
  assert.deepEqual(listApiParameters(query, clientsList), {
    page: 1,
    pageSize: 20,
    sort: "legalName:asc",
    filter: undefined,
  });
  assert.equal(listHref(basePath, query, clientsList), basePath);
});

test("clientsList_SearchKindsStatusAndSort_ReachTheApiAsTheAddressHoldsThem", () => {
  const { query, canonical } = readListQuery(
    {
      search: "North & south",
      kind: ["registered", "overseas"],
      status: "inactive",
      sort: "paymentDays:desc",
      size: "50",
      page: "3",
    },
    clientsList,
  );

  assert.equal(canonical, true);
  assert.deepEqual(listApiParameters(query, clientsList), {
    page: 3,
    pageSize: 50,
    sort: "paymentDays:desc",
    filter: "text:contains:North%20%26%20south;kind:in:registered|overseas;status:in:inactive",
  });
});

test("clientsList_ASearchLongerThanTheLimit_IsLeftOutOfTheAddress", () => {
  const { query, canonical } = readListQuery({ search: "x".repeat(clientSearchMaxLength + 1) }, clientsList);

  assert.equal(canonical, false);
  assert.deepEqual(query.filters, {});
});

test("clientsList_KindsAndStatusesItDoesNotKnow_AreLeftOut", () => {
  const { query, canonical } = readListQuery(
    { kind: ["export", "overseas"], status: "deleted" },
    clientsList,
  );

  assert.equal(canonical, false);
  assert.deepEqual(query.filters, { kind: ["overseas"] });
});

test("clientsList_ASortFieldItDoesNotOffer_FallsBackToTheNameFromAToZ", () => {
  for (const sort of ["city:desc", "kind:asc"]) {
    const { query, canonical } = readListQuery({ sort }, clientsList);

    assert.equal(canonical, false);
    assert.deepEqual(query.sort, { field: "legalName", direction: "asc" });
  }
});

import assert from "node:assert/strict";
import { test } from "node:test";

import { clientKinds, clientStatuses } from "../lists/clients.list.ts";

import { kindLabel, paymentDaysText, paymentDueText, statusLabel } from "./client-text.ts";

test("kindLabel_EachKind_HasALabelOfItsOwn", () => {
  assert.equal(kindLabel("specialEconomicZone"), "SEZ unit or developer");
  assert.equal(new Set(clientKinds.map(kindLabel)).size, clientKinds.length);
});

test("statusLabel_EachStatus_HasALabelOfItsOwn", () => {
  assert.deepEqual(clientStatuses.map(statusLabel), ["Active", "Inactive"]);
});

test("paymentDueText_NoneOneAndManyDays_ReadAsAPersonSaysThem", () => {
  assert.deepEqual([0, 1, 30].map(paymentDaysText), ["On the invoice date", "1 day", "30 days"]);
  assert.deepEqual([0, 1, 30].map(paymentDueText), [
    "On the invoice date",
    "1 day after the invoice date",
    "30 days after the invoice date",
  ]);
});

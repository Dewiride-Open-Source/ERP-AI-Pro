import assert from "node:assert/strict";
import { test } from "node:test";

import { apiDateOf } from "@/shared/api/dates/date-only";

import { milestoneRows, milestoneTotal, rateRows } from "./engagement-amount-rows.ts";

test("rateRows_ARateOfADesignation_SaysItsRateItsUnitAndItsFirstDay", () => {
  const [row] = rateRows(
    [
      {
        designationId: "d-1",
        designationName: "Senior Engineer",
        amount: 2500,
        unit: "hour",
        effectiveFrom: apiDateOf("2026-04-01"),
      },
    ],
    "INR",
  );

  assert.deepEqual(row?.cells, {
    designation: "Senior Engineer",
    rate: "₹2,500.00 per hour",
    from: "01-04-2026",
  });
});

test("rateRows_ADesignationNobodyHoldsARecordOf_IsSaidToBeDeleted", () => {
  const [row] = rateRows(
    [
      {
        designationId: "d-1",
        designationName: null,
        amount: 100,
        unit: "day",
        effectiveFrom: apiDateOf("2026-04-01"),
      },
    ],
    "USD",
  );

  assert.equal(row?.cells["designation"], "A designation that was deleted");
  assert.equal(row?.cells["rate"], "$100.00 per day");
});

test("rateRows_TwoRatesOfOneDesignation_HaveIdsOfTheirOwn", () => {
  const rate = { designationId: "d-1", designationName: "Engineer", amount: 100, unit: "hour" } as const;
  const rows = rateRows(
    [
      { ...rate, effectiveFrom: apiDateOf("2026-04-01") },
      { ...rate, effectiveFrom: apiDateOf("2027-04-01") },
    ],
    "INR",
  );

  assert.equal(new Set(rows.map((row) => row.id)).size, 2);
});

test("milestoneRows_AMilestone_SaysItsAmountAndItsExpectedDate", () => {
  const [row] = milestoneRows(
    [{ id: "m-1", name: "Go live", amount: 150000.5, expectedOn: apiDateOf("2026-09-30") }],
    "INR",
  );

  assert.deepEqual(row, {
    id: "m-1",
    cells: { milestone: "Go live", amount: "₹1,50,000.50", expected: "30-09-2026" },
  });
});

test("milestoneTotal_AmountsWithPaise_AddUpExactly", () => {
  const milestones = [0.1, 0.2, 0.3].map((amount) => ({ amount }));

  assert.equal(milestoneTotal(milestones, "INR"), "₹0.60 in all.");
});

test("milestoneTotal_TheLargestAmounts_KeepTheirPaise", () => {
  const milestones = [{ amount: 999_999_999_999.99 }, { amount: 999_999_999_999.99 }];

  assert.equal(milestoneTotal(milestones, "INR"), "₹19,99,99,99,99,999.98 in all.");
});

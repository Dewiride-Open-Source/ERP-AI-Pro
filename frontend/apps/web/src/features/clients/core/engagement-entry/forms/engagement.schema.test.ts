import assert from "node:assert/strict";
import { test } from "node:test";

import { apiDateOf } from "@/shared/api/dates/date-only";
import { formMessages } from "@/shared/forms/errors/form-messages";

import {
  changeEngagementSchema,
  changeEngagementValues,
  emptyMilestone,
  emptyRate,
  newEngagementSchema,
  newEngagementValues,
  type AmountStyle,
  type EngagementValues,
} from "./engagement.schema.ts";

const clientId = "0199a5b2-6f0e-7c44-9a5d-3f7f0d6c1b2a";

const responsibleId = "0199a5b2-6f0e-7c44-9a5d-3f7f0d6c1b2b";

const engineer = "0199a5b2-6f0e-7c44-9a5d-3f7f0d6c1b2c";

const tester = "0199a5b2-6f0e-7c44-9a5d-3f7f0d6c1b2d";

const engagementId = "0199a5b2-6f0e-7c44-9a5d-3f7f0d6c1b2e";

const milestoneId = "0199a5b2-6f0e-7c44-9a5d-3f7f0d6c1b2f";

const rupees: AmountStyle = { minorUnits: 2, symbol: "₹" };

const contract: EngagementValues = {
  ...newEngagementValues(clientId, responsibleId),
  name: "Website rebuild",
  startsOn: "2026-04-01",
  endsOn: "2027-03-31",
};

const byTime: EngagementValues = {
  ...contract,
  rates: [{ designationId: engineer, unit: "hour", amount: "1500", effectiveFrom: "" }],
};

const atAPrice: EngagementValues = { ...contract, billing: "fixedPrice", amount: "500000" };

const byTheMonth: EngagementValues = { ...contract, billing: "monthly", amount: "50000" };

const byMilestones: EngagementValues = {
  ...contract,
  billing: "milestones",
  milestones: [{ milestoneId: "", name: "Design approved", amount: "200000", expectedOn: "2026-06-30" }],
};

function messagesOf(values: unknown, style: AmountStyle = rupees): Record<string, string[]> {
  const parsed = newEngagementSchema(style).safeParse(values);
  if (parsed.success) return {};
  const messages: Record<string, string[]> = {};
  for (const { path, message } of parsed.error.issues) {
    (messages[path.join(".")] ??= []).push(message);
  }
  return messages;
}

test("newEngagementSchema_TimeWorked_IsTidiedAndLeavesOutTheOtherAmounts", () => {
  const parsed = newEngagementSchema(rupees).parse({
    ...byTime,
    name: "  Website rebuild ",
    amount: "12",
    rates: [
      { designationId: engineer, unit: "hour", amount: "1,500.00", effectiveFrom: "" },
      { designationId: tester, unit: "day", amount: "9000", effectiveFrom: "2026-10-01" },
    ],
    orderNumber: " PO-2026-118 ",
    orderDate: "2026-03-20",
  });

  assert.deepEqual(parsed, {
    clientId,
    name: "Website rebuild",
    startsOn: "2026-04-01",
    endsOn: "2027-03-31",
    billing: "timeWorked",
    amount: undefined,
    rates: [
      { designationId: engineer, unit: "hour", amount: "1500.00", effectiveFrom: undefined },
      { designationId: tester, unit: "day", amount: "9000", effectiveFrom: "2026-10-01" },
    ],
    milestones: undefined,
    orderNumber: "PO-2026-118",
    orderDate: "2026-03-20",
    responsibleId,
    reminderDays: 30,
  });
});

test("newEngagementSchema_AFixedPriceAndAnAmountAMonth_TakeTheOneAmount", () => {
  for (const values of [atAPrice, byTheMonth]) {
    const parsed = newEngagementSchema(rupees).parse(values);

    assert.equal(parsed.amount, values.amount);
    assert.equal(parsed.rates, undefined);
    assert.equal(parsed.milestones, undefined);
  }
});

test("newEngagementSchema_Milestones_NeedANameAnAmountAndADate", () => {
  assert.deepEqual(newEngagementSchema(rupees).parse(byMilestones).milestones, [
    { milestoneId: undefined, name: "Design approved", amount: "200000", expectedOn: "2026-06-30" },
  ]);
  assert.deepEqual(
    messagesOf({ ...byMilestones, milestones: [...byMilestones.milestones, emptyMilestone()] }),
    {
      "milestones.1.name": ["Enter the milestone's name."],
      "milestones.1.amount": ["Enter the milestone's amount."],
      "milestones.1.expectedOn": ["Enter the expected date."],
    },
  );
});

test("newEngagementSchema_AFormLeftEmpty_AsksForEverythingItNeeds", () => {
  assert.deepEqual(messagesOf(newEngagementValues(clientId, undefined)), {
    name: ["Enter a name for the contract."],
    startsOn: ["Enter the first day of the contract."],
    responsibleId: ["Choose the person responsible."],
    "rates.0.designationId": ["Choose the designation."],
    "rates.0.amount": ["Enter the rate."],
  });
});

test("newEngagementSchema_AMissingAmount_IsAskedForByItsOwnName", () => {
  assert.deepEqual(messagesOf({ ...atAPrice, amount: "" }), { amount: ["Enter the price."] });
  assert.deepEqual(messagesOf({ ...byTheMonth, amount: "" }), { amount: ["Enter the amount a month."] });
});

test("newEngagementSchema_AnEndBeforeTheStart_IsRefusedBesideTheEnd", () => {
  assert.deepEqual(messagesOf({ ...atAPrice, endsOn: "2026-03-31" }), {
    endsOn: ["Enter a date on or after 01-04-2026, the first day of the contract."],
  });
  assert.deepEqual(messagesOf({ ...atAPrice, endsOn: "2026-04-01" }), {});
  assert.deepEqual(messagesOf({ ...atAPrice, endsOn: "" }), {});
});

test("newEngagementSchema_AnEndBeforeTheStartOfAContractWithoutAName_IsRefusedTogetherWithTheMissingName", () => {
  assert.deepEqual(messagesOf({ ...atAPrice, name: "", endsOn: "2026-03-31" }), {
    name: ["Enter a name for the contract."],
    endsOn: ["Enter a date on or after 01-04-2026, the first day of the contract."],
  });
});

test("newEngagementSchema_ARateOutsideTheContract_IsRefusedBesideItsDate", () => {
  const rate = { designationId: engineer, unit: "hour", amount: "1500" } as const;

  assert.deepEqual(
    messagesOf({
      ...byTime,
      rates: [
        { ...rate, effectiveFrom: "2026-03-31" },
        { ...rate, effectiveFrom: "2027-04-01" },
        { ...rate, effectiveFrom: "2027-03-31" },
      ],
    }),
    {
      "rates.0.effectiveFrom": ["Enter a date on or after 01-04-2026, the first day of the contract."],
      "rates.1.effectiveFrom": ["Enter a date on or before 31-03-2027, the last day of the contract."],
    },
  );
});

test("newEngagementSchema_TwoRatesOfADesignationFromOneDay_AreRefusedBesideTheLaterOne", () => {
  const rate = { designationId: engineer, unit: "hour", amount: "1500" } as const;

  assert.deepEqual(
    messagesOf({
      ...byTime,
      rates: [
        { ...rate, effectiveFrom: "" },
        { ...rate, designationId: tester, effectiveFrom: "" },
        { ...rate, unit: "day", effectiveFrom: "2026-04-01" },
      ],
    }),
    { "rates.2.effectiveFrom": ["This designation already has a rate from that day."] },
  );
});

test("newEngagementSchema_RowsWithoutADesignation_AreNotCalledTwiceTheSame", () => {
  assert.deepEqual(messagesOf({ ...byTime, rates: [emptyRate("hour"), emptyRate("hour")] }), {
    "rates.0.designationId": ["Choose the designation."],
    "rates.0.amount": ["Enter the rate."],
    "rates.1.designationId": ["Choose the designation."],
    "rates.1.amount": ["Enter the rate."],
  });
});

test("newEngagementSchema_ABadDate_IsRefusedOnceByItsOwnRule", () => {
  const realDate = "Enter a real date as day-month-year, for example 31-03-2026.";

  assert.deepEqual(
    messagesOf({
      ...byTime,
      startsOn: "31-02",
      endsOn: "31-02",
      rates: [{ designationId: engineer, unit: "hour", amount: "1500", effectiveFrom: "31-02" }],
    }),
    { startsOn: [realDate], endsOn: [realDate], "rates.0.effectiveFrom": [realDate] },
  );
});

test("newEngagementSchema_AnOrder_NeedsItsNumberWhenItHasADate", () => {
  assert.deepEqual(messagesOf({ ...atAPrice, orderDate: "2026-03-20" }), {
    orderNumber: ["Enter the order's number too, or leave its date empty."],
  });
  assert.deepEqual(messagesOf({ ...atAPrice, orderNumber: "PO-1" }), {});
  assert.deepEqual(messagesOf({ ...atAPrice, orderNumber: "PO-2026-000000001" }), {
    orderNumber: ["Use 16 characters or fewer."],
  });
});

test("newEngagementSchema_ReminderDays_AreZeroToAYearOrNone", () => {
  const refused = ["Enter a whole number of days from 0 to 365, or leave it empty."];

  assert.equal(newEngagementSchema(rupees).parse({ ...atAPrice, reminderDays: " " }).reminderDays, undefined);
  assert.equal(newEngagementSchema(rupees).parse({ ...atAPrice, reminderDays: "0" }).reminderDays, 0);
  assert.equal(newEngagementSchema(rupees).parse({ ...atAPrice, reminderDays: " 365 " }).reminderDays, 365);
  for (const reminderDays of ["366", "-1", "1.5", "a week"]) {
    assert.deepEqual(messagesOf({ ...atAPrice, reminderDays }), { reminderDays: refused });
  }
});

test("newEngagementSchema_AnAmount_KeepsToTheDecimalsOfItsCurrency", () => {
  const yen: AmountStyle = { minorUnits: 0, symbol: "JP¥" };
  const dinar: AmountStyle = { minorUnits: 3, symbol: "KWD" };
  const unknown: AmountStyle = { minorUnits: undefined, symbol: "AED" };

  assert.deepEqual(messagesOf({ ...atAPrice, amount: "10.005" }), {
    amount: ["Enter at most 2 digits after the decimal point."],
  });
  assert.deepEqual(messagesOf({ ...atAPrice, amount: "0" }), {
    amount: ["Enter an amount of at least ₹0.01."],
  });
  assert.deepEqual(messagesOf({ ...atAPrice, amount: "1000000000000" }), {
    amount: ["Enter an amount of at most ₹9,99,99,99,99,999.99."],
  });
  assert.deepEqual(messagesOf({ ...atAPrice, amount: "10.5" }, yen), { amount: ["Enter a whole amount."] });
  assert.deepEqual(messagesOf({ ...atAPrice, amount: "0" }, yen), {
    amount: ["Enter an amount of at least JP¥1."],
  });
  assert.deepEqual(messagesOf({ ...atAPrice, amount: "10.005" }, dinar), {});
  assert.deepEqual(messagesOf({ ...atAPrice, amount: "0" }, dinar), {
    amount: ["Enter an amount of at least KWD 0.001."],
  });
  assert.deepEqual(messagesOf({ ...atAPrice, amount: "10.0005" }, unknown), {});
});

test("newEngagementSchema_MoreRowsThanTheErpTakes_AreRefused", () => {
  const rates = Array.from({ length: 101 }, (_, index) => ({
    designationId: `0199a5b2-6f0e-7c44-9a5d-${String(index).padStart(12, "0")}`,
    unit: "hour" as const,
    amount: "1",
    effectiveFrom: "",
  }));

  assert.equal(newEngagementSchema(rupees).safeParse({ ...byTime, rates }).success, false);
  assert.deepEqual(messagesOf({ ...byTime, rates: rates.slice(0, 100) }), {});
});

test("newEngagementSchema_AWayOfBillingItDoesNotKnow_IsRefusedAsAChoice", () => {
  assert.deepEqual(messagesOf({ ...contract, billing: "barter" }), {
    billing: ["Choose how the work is billed."],
  });
});

test("changeEngagementSchema_WithoutItsIdOrVersion_SaysThePageIsOutOfDate", () => {
  const parsed = changeEngagementSchema(rupees).safeParse({ ...atAPrice, id: "", version: "" });

  assert.equal(parsed.success, false);
  assert.deepEqual(
    parsed.error.issues.map(({ path, message }) => [path.join("."), message]),
    [
      ["id", formMessages.pageOutOfDate],
      ["version", formMessages.pageOutOfDate],
    ],
  );
});

test("changeEngagementValues_AContractByTime_OpensWithItsRates", () => {
  const values = changeEngagementValues(clientId, {
    id: engagementId,
    name: "Website rebuild",
    startsOn: apiDateOf("2026-04-01"),
    endsOn: null,
    billing: "timeWorked",
    currency: "INR",
    amount: null,
    rates: [
      { designationId: engineer, unit: "hour", amount: 1500.5, effectiveFrom: apiDateOf("2026-04-01") },
      { designationId: engineer, unit: "day", amount: 12000, effectiveFrom: apiDateOf("2026-10-01") },
    ],
    milestones: [],
    orderNumber: null,
    orderDate: null,
    responsibleId,
    reminderDays: null,
    version: "AAAAAAAAB9E=",
  });

  assert.deepEqual(values, {
    clientId,
    id: engagementId,
    name: "Website rebuild",
    startsOn: "2026-04-01",
    endsOn: "",
    billing: "timeWorked",
    amount: "",
    rates: [
      { designationId: engineer, unit: "hour", amount: "1500.5", effectiveFrom: "" },
      { designationId: engineer, unit: "day", amount: "12000", effectiveFrom: "2026-10-01" },
    ],
    milestones: [emptyMilestone()],
    orderNumber: "",
    orderDate: "",
    responsibleId,
    reminderDays: "",
    version: "AAAAAAAAB9E=",
  });
  assert.equal(changeEngagementSchema(rupees).safeParse(values).success, true);
});

test("changeEngagementValues_AContractByMilestones_KeepsEachMilestoneItsOwn", () => {
  const values = changeEngagementValues(clientId, {
    id: engagementId,
    name: "Website rebuild",
    startsOn: apiDateOf("2026-04-01"),
    endsOn: apiDateOf("2027-03-31"),
    billing: "milestones",
    currency: "INR",
    amount: null,
    rates: [],
    milestones: [
      { id: milestoneId, name: "Design approved", amount: 200000, expectedOn: apiDateOf("2026-06-30") },
    ],
    orderNumber: "PO-1",
    orderDate: apiDateOf("2026-03-20"),
    responsibleId,
    reminderDays: 0,
    version: "AAAAAAAAB9E=",
  });
  const parsed = changeEngagementSchema(rupees).parse(values);

  assert.deepEqual(values.rates, [emptyRate("hour")]);
  assert.equal(values.reminderDays, "0");
  assert.deepEqual(parsed.milestones, [
    { milestoneId, name: "Design approved", amount: "200000", expectedOn: "2026-06-30" },
  ]);
  assert.equal(parsed.version, "AAAAAAAAB9E=");
});

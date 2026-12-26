import assert from "node:assert/strict";
import { test } from "node:test";

import { formMessages } from "@/shared/forms/errors/form-messages";

import { taxDeductionSchema, taxDeductions, taxDeductionValues } from "./tax-deduction.schema.ts";

const id = "0199a5b2-6f0e-7c44-9a5d-3f7f0d6c1b2a";

const version = "AAAAAAAAB9E=";

function messageOf(values: unknown): string | undefined {
  return taxDeductionSchema.safeParse(values).error?.issues[0]?.message;
}

test("taxDeductionSchema_EachChoice_IsTaken", () => {
  for (const taxDeduction of taxDeductions) {
    assert.deepEqual(taxDeductionSchema.parse({ id, taxDeduction, version }), { id, taxDeduction, version });
  }
});

test("taxDeductionSchema_NoChoiceOrOneItDoesNotKnow_IsAskedFor", () => {
  const expected = "Choose what this client holds back tax for.";

  assert.equal(messageOf({ id, version }), expected);
  assert.equal(messageOf({ id, taxDeduction: "rent", version }), expected);
});

test("taxDeductionSchema_AVersionThatWasNotRead_MeansThePageIsOutOfDate", () => {
  assert.equal(messageOf({ id, taxDeduction: "nothing", version: "" }), formMessages.pageOutOfDate);
});

test("taxDeductionValues_BeforeAndAfterTheChoice_AreWhatTheFormOpensWith", () => {
  assert.deepEqual(taxDeductionValues(id, undefined, version), { id, version });
  assert.deepEqual(taxDeductionValues(id, "nothing", version), { id, taxDeduction: "nothing", version });
});

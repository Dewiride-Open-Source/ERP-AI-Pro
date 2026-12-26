import assert from "node:assert/strict";
import { test } from "node:test";

import { formMessages } from "@/shared/forms/errors/form-messages";

import {
  changeLetterSchema,
  changeLetterValues,
  letterNumberMaxLength,
  newLetterSchema,
  newLetterValues,
} from "./letter.schema.ts";

const version = "AAAAAAAAB9E=";

function messageOf(values: unknown): string | undefined {
  return newLetterSchema.safeParse(values).error?.issues[0]?.message;
}

test("newLetterSchema_ANumberTypedInGroupsAndLowerCase_IsTidied", () => {
  assert.deepEqual(newLetterSchema.parse({ financialYear: "2026-27", number: " ad27 0326 000000a " }), {
    financialYear: "2026-27",
    number: "AD270326000000A",
  });
});

test("newLetterSchema_ANumberWithSlashesAndHyphens_IsTaken", () => {
  assert.equal(
    newLetterSchema.parse({ financialYear: "2017-18", number: "ST/2017-18/42" }).number,
    "ST/2017-18/42",
  );
});

test("newLetterSchema_WhatIsNoNumber_IsRefusedInWords", () => {
  const malformed = `Use at most ${letterNumberMaxLength} letters, digits, slashes and hyphens.`;

  assert.equal(messageOf({ financialYear: "2026-27", number: "  " }), "Enter the number of the LUT.");
  assert.equal(messageOf({ financialYear: "2026-27", number: "AD_27" }), malformed);
  assert.equal(
    messageOf({ financialYear: "2026-27", number: "A".repeat(letterNumberMaxLength + 1) }),
    malformed,
  );
  assert.equal(messageOf({ financialYear: "2026-27", number: "A".repeat(letterNumberMaxLength) }), undefined);
});

test("newLetterSchema_NoFinancialYear_IsAskedFor", () => {
  for (const financialYear of ["", "2026", undefined]) {
    assert.equal(messageOf({ financialYear, number: "AD270326000000A" }), "Choose the financial year.");
  }
});

test("changeLetterSchema_AVersionThatWasNotRead_MeansThePageIsOutOfDate", () => {
  const parsed = changeLetterSchema.safeParse({ financialYear: "2026-27", number: "AD270326000000A" });

  assert.equal(parsed.error?.issues[0]?.message, formMessages.pageOutOfDate);
});

test("newLetterValues_TheCurrentYear_IsChosenWhileItHasNoLetter", () => {
  assert.deepEqual(newLetterValues(["2027-28", "2026-27", "2025-26"], "2026-27"), {
    financialYear: "2026-27",
    number: "",
  });
});

test("newLetterValues_ACurrentYearThatHasOne_StartsWithTheLatestYearWithout", () => {
  assert.equal(newLetterValues(["2027-28", "2025-26"], "2026-27").financialYear, "2027-28");
  assert.equal(newLetterValues([], "2026-27").financialYear, "");
});

test("changeLetterValues_ALetter_OpensWithItsNumber", () => {
  const letter = { financialYear: "2026-27", number: "AD270326000000A", version };

  assert.deepEqual(changeLetterValues(letter), letter);
});

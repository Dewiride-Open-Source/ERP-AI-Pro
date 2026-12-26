import assert from "node:assert/strict";
import { test } from "node:test";

import type { GstRegistrationResponse, LetterOfUndertakingResponse } from "@dewiride/erp-api-client";

import { gstRegistrationOf, UnreadableAnswerError } from "./gst-registration.ts";

const version = "AAAAAAAAB9E=";

const letter: LetterOfUndertakingResponse = { financialYear: "2026-27", number: "AD270326000000A", version };

const registration: GstRegistrationResponse = {
  gstin: "27AAAAA0000A1Z5",
  stateCode: "27",
  stateName: "Maharashtra",
  currentFinancialYear: "2026-27",
  lettersOfUndertaking: [letter],
  version,
};

test("gstRegistrationOf_ANumberWithItsLetters_KeepsAllOfThem", () => {
  assert.deepEqual(gstRegistrationOf(registration), {
    number: { gstin: "27AAAAA0000A1Z5", stateCode: "27", stateName: "Maharashtra", version },
    currentYear: "2026-27",
    letters: [letter],
  });
});

test("gstRegistrationOf_BeforeTheNumberIsEntered_HasOnlyTheYear", () => {
  const answer: GstRegistrationResponse = {
    gstin: null,
    stateCode: null,
    stateName: null,
    currentFinancialYear: "2026-27",
    lettersOfUndertaking: [],
    version: null,
  };

  assert.deepEqual(gstRegistrationOf(answer), { number: undefined, currentYear: "2026-27", letters: [] });
});

test("gstRegistrationOf_AStateWithoutAName_LeavesTheNameOut", () => {
  assert.equal(gstRegistrationOf({ ...registration, stateName: null }).number?.stateName, undefined);
});

test("gstRegistrationOf_AnAnswerWithoutAMemberItNeeds_IsUnreadable", () => {
  for (const answer of [
    { ...registration, currentFinancialYear: null },
    { ...registration, stateCode: null },
    { ...registration, version: null },
    { ...registration, lettersOfUndertaking: [{ ...letter, financialYear: null }] },
    { ...registration, lettersOfUndertaking: [{ ...letter, number: null }] },
    { ...registration, lettersOfUndertaking: [{ ...letter, version: null }] },
  ]) {
    assert.throws(() => gstRegistrationOf(answer), UnreadableAnswerError);
  }
});

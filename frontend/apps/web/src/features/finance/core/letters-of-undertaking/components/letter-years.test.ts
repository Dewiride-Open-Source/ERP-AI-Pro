import assert from "node:assert/strict";
import { test } from "node:test";

import type { LetterOfUndertaking } from "../../gst-registration/components/gst-registration.ts";

import { letterOfThisYear, yearsWithoutLetter } from "./letter-years.ts";

function letterOf(financialYear: string): LetterOfUndertaking {
  return { financialYear, number: "AD270326000000A", version: "AAAAAAAAB9E=" };
}

test("yearsWithoutLetter_NoLetterYet_RunsFromTheYearAfterTheCurrentOneBackToTheFirstOfGst", () => {
  assert.deepEqual(yearsWithoutLetter({ currentYear: "2019-20", letters: [] }), [
    "2020-21",
    "2019-20",
    "2018-19",
    "2017-18",
  ]);
});

test("yearsWithoutLetter_YearsThatHaveOne_AreLeftOut", () => {
  assert.deepEqual(
    yearsWithoutLetter({ currentYear: "2019-20", letters: [letterOf("2019-20"), letterOf("2017-18")] }),
    ["2020-21", "2018-19"],
  );
});

test("yearsWithoutLetter_EveryYearHasOne_IsEmpty", () => {
  assert.deepEqual(
    yearsWithoutLetter({ currentYear: "2017-18", letters: [letterOf("2018-19"), letterOf("2017-18")] }),
    [],
  );
});

test("yearsWithoutLetter_TheTurnOfTheCentury_IsWrittenWithTwoDigits", () => {
  assert.deepEqual(yearsWithoutLetter({ currentYear: "2098-99", letters: [] }).slice(0, 2), [
    "2099-00",
    "2098-99",
  ]);
});

test("yearsWithoutLetter_AYearItCannotRead_IsAnError", () => {
  assert.throws(() => yearsWithoutLetter({ currentYear: "2026", letters: [] }), TypeError);
});

test("letterOfThisYear_OnlyALetterOfTheCurrentYear_Counts", () => {
  const letters = [letterOf("2027-28"), letterOf("2025-26")];

  assert.equal(letterOfThisYear({ currentYear: "2026-27", letters }), undefined);
  assert.equal(letterOfThisYear({ currentYear: "2025-26", letters }), letters[1]);
});

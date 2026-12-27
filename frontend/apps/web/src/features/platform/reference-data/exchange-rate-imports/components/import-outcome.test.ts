import assert from "node:assert/strict";
import { test } from "node:test";

import { fileSummaryText, importButtonText, importedRatesHref, importOutcomeText } from "./import-outcome.ts";
import type { RatesFileRow } from "./rates-file.ts";

const basePath = "/platform/reference-data/exchange-rates";

function row(line: number, currency: string, rateDate: string): RatesFileRow {
  return { line, currency, rateDate, rate: "1", unit: "1", source: "" };
}

test("importOutcomeText_RecordedAndUnchanged_SaysHowManyOfEach", () => {
  assert.equal(importOutcomeText(3, 0), "Recorded 3 rates.");
  assert.equal(importOutcomeText(1, 0), "Recorded 1 rate.");
  assert.equal(
    importOutcomeText(2, 1),
    "Recorded 2 rates. 1 rate was already recorded and was left as it was.",
  );
  assert.equal(
    importOutcomeText(0, 1_200),
    "Recorded no new rates. 1,200 rates were already recorded and were left as they were.",
  );
});

test("fileSummaryText_FileWithoutProblems_SaysHowManyRatesItHolds", () => {
  assert.equal(
    fileSummaryText("rates.csv", { rows: [row(2, "USD", "2026-11-07")], problems: [] }),
    "rates.csv holds 1 rate.",
  );
});

test("fileSummaryText_FileWithProblems_AsksToCorrectThemInTheFile", () => {
  assert.equal(
    fileSummaryText("rates.csv", {
      rows: [],
      problems: [
        { line: 2, text: "Line 2: the rate is blank." },
        { line: 3, text: "Line 3: the date is blank." },
      ],
    }),
    "rates.csv has 2 problems, so it cannot be imported yet. Correct them in the file, then choose it again.",
  );
  assert.equal(
    fileSummaryText("rates.csv", { rows: [], problems: [{ line: undefined, text: "The file is empty." }] }),
    "rates.csv has 1 problem, so it cannot be imported yet. Correct it in the file, then choose it again.",
  );
});

test("importButtonText_Rates_CountsThem", () => {
  assert.equal(importButtonText(1), "Import 1 rate");
  assert.equal(importButtonText(1_000), "Import 1,000 rates");
});

test("importedRatesHref_FileRows_FindTheirCurrenciesBetweenTheirFirstAndLastDay", () => {
  assert.equal(
    importedRatesHref(basePath, [
      row(2, "USD", "2026-11-07"),
      row(3, "CHF", "2026-11-01"),
      row(4, "USD", "2026-11-03"),
    ]),
    `${basePath}?currency=CHF&currency=USD&dayFrom=2026-11-01&dayTo=2026-11-07`,
  );
});

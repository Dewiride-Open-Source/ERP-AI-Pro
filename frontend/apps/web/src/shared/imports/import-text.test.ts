import assert from "node:assert/strict";
import { test } from "node:test";

import { formFailed, formInvalid, formSucceeded } from "../forms/state/form-state.ts";

import type { ImportedFile } from "./csv-file.ts";
import { fileRefusalText, inLineOrder, problemsText, withFileLines, type SentRows } from "./import-text.ts";

const imported: ImportedFile = {
  noun: { one: "rate", other: "rates" },
  maxRows: 1_000,
  maxBytes: 1_048_576,
};

const sent: SentRows = { member: "rates", lines: [2, 3, 5, 6], nothingSaved: "No rate was recorded." };

test("fileRefusalText_EveryRefusal_NamesTheFileAndWhatToDo", () => {
  assert.equal(
    fileRefusalText("a.csv", "empty", imported),
    "a.csv is empty. Choose a CSV file that holds rates.",
  );
  assert.equal(
    fileRefusalText("a.csv", "too-large", imported),
    "a.csv is larger than 1 MB, more than 1,000 rates need. Split it into smaller files.",
  );
  assert.equal(
    fileRefusalText("a.xlsx", "not-csv", imported),
    "a.xlsx is not a CSV file. In Excel, save the sheet as CSV UTF-8 (Comma delimited), then choose that file.",
  );
  assert.equal(
    fileRefusalText("a.xlsx", "unsupported-type", imported),
    fileRefusalText("a.xlsx", "not-csv", imported),
  );
  assert.equal(
    fileRefusalText("a.csv", "not-utf8", imported),
    "a.csv is not saved as UTF-8 text. In Excel, save it as CSV UTF-8 (Comma delimited), then choose it again.",
  );
  assert.equal(fileRefusalText("a.csv", "unreadable", imported), "a.csv could not be read. Choose it again.");
});

test("problemsText_OneAndMany_AskToCorrectThemInTheFile", () => {
  assert.equal(
    problemsText("a.csv", 1),
    "a.csv has 1 problem, so it cannot be imported yet. Correct it in the file, then choose it again.",
  );
  assert.equal(
    problemsText("a.csv", 1_200),
    "a.csv has 1,200 problems, so it cannot be imported yet. Correct them in the file, then choose it again.",
  );
});

test("withFileLines_RefusedRows_AreNamedByTheirLinesInLineOrder", () => {
  const answer = formInvalid({
    fieldErrors: {
      "rates.3.rate": ["Already recorded."],
      "rates.0.currency": ["No currency."],
      "rates.1": ["No row may be empty."],
    },
  });

  assert.deepEqual(withFileLines(answer, sent), {
    status: "invalid",
    fieldErrors: {},
    formErrors: [
      "No rate was recorded.",
      "Line 2: No currency.",
      "Line 3: No row may be empty.",
      "Line 6: Already recorded.",
    ],
  });
});

test("withFileLines_ColumnsWithNames_AreNamedToo", () => {
  const answer = formInvalid({ fieldErrors: { "rates.0.rate": ["Refused."], "rates.0.unit": ["Refused."] } });
  const columnName = (field: string) => (field === "rate" ? "Rate in rupees" : undefined);

  assert.deepEqual(withFileLines(answer, { ...sent, columnName }), {
    status: "invalid",
    fieldErrors: {},
    formErrors: ["No rate was recorded.", "Line 2, Rate in rupees: Refused.", "Line 2: Refused."],
  });
});

test("withFileLines_ProblemOfTheWholeRequestOrAnUnknownRow_StaysAsTheApiWordedIt", () => {
  const answer = formInvalid({
    fieldErrors: { rates: ["Too many rates."], "rates.9.rate": ["Refused."], "days.0.rate": ["Unknown."] },
    formErrors: ["Something else."],
  });

  assert.deepEqual(withFileLines(answer, sent), {
    status: "invalid",
    fieldErrors: {},
    formErrors: ["No rate was recorded.", "Something else.", "Too many rates.", "Refused.", "Unknown."],
  });
});

test("withFileLines_AnswerThatIsNoRefusalOfRows_IsKept", () => {
  const failed = formFailed("Someone recorded a rate meanwhile.", { code: "concurrency.conflict" });
  const succeeded = formSucceeded();

  assert.equal(withFileLines(failed, sent), failed);
  assert.equal(withFileLines(succeeded, sent), succeeded);
});

test("inLineOrder_ProblemsOfTheFileAndOfRows_PutTheFileFirstAndKeepTheOrderOfOneLine", () => {
  const problems = [
    { line: 4, text: "first of 4" },
    { line: 2, text: "of 2" },
    { line: undefined, text: "of the file" },
    { line: 4, text: "second of 4" },
  ];

  assert.deepEqual(
    inLineOrder(problems).map(({ text }) => text),
    ["of the file", "of 2", "first of 4", "second of 4"],
  );
});

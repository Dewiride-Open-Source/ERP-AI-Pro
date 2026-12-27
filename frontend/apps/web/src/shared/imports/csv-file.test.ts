import assert from "node:assert/strict";
import { test } from "node:test";

import {
  countedRows,
  problemOfRow,
  readCsvFile,
  shownCell,
  type CsvFile,
  type CsvFileLayout,
} from "./csv-file.ts";

const layout: CsvFileLayout<"name" | "city"> = {
  columns: { name: "Name of person", city: "City" },
  requiredColumns: ["name"],
  columnAdvice: "the columns are Name of person and City",
  noun: { one: "person", other: "people" },
  maxRows: 3,
  maxBytes: 1_024,
};

function read(text: string): CsvFile<string> {
  return readCsvFile(text, layout, (cell, line) =>
    cell("name") === ""
      ? { problems: [{ column: "Name of person", message: "Enter the name." }, { message: "not a person." }] }
      : { row: `${line} ${cell("name")} of ${cell("city") || "nowhere"}` },
  );
}

function problemsOf(text: string): string[] {
  const { rows, problems } = read(text);
  assert.deepEqual(rows, []);
  return problems.map((problem) => problem.text);
}

test("readCsvFile_ColumnsInAnyOrderHoweverTheyAreWritten_GiveEachRowItsCells", () => {
  assert.deepEqual(read("CITY., name of  Person\n Pune ,Asha\n\n,Ravi\nGoa,Meera\n"), {
    rows: ["2 Asha of Pune", "4 Ravi of nowhere", "5 Meera of Goa"],
    problems: [],
  });
  assert.deepEqual(read("Name-of-person\nAsha\n").rows, ["2 Asha of nowhere"]);
});

test("readCsvFile_RowsWithProblems_AreNamedByTheirLineBesideTheOthers", () => {
  assert.deepEqual(read("Name of person,City\nAsha,Pune\n,Goa\n"), {
    rows: ["2 Asha of Pune"],
    problems: [
      { line: 3, text: "Line 3, Name of person: Enter the name." },
      { line: 3, text: "Line 3: not a person." },
    ],
  });
});

test("readCsvFile_UnknownMissingOrRepeatedColumns_AreRefusedOnTheHeaderLine", () => {
  assert.deepEqual(problemsOf("City,Town,city\nPune,Pune,Pune\n"), [
    'Line 1: "Town" is not a column the import knows; the columns are Name of person and City.',
    "Line 1: the column City appears twice.",
    "Line 1: the header line names no Name of person column.",
  ]);
});

test("readCsvFile_CellOutsideTheNamedColumns_IsRefusedAndBlankOnesAreIgnored", () => {
  assert.deepEqual(read("Name of person,\nAsha,,\nRavi,extra\n"), {
    rows: ["2 Asha of nowhere"],
    problems: [
      {
        line: 3,
        text: 'Line 3: "extra" stands in a column without a name. Name the column in the header line, or delete the cell.',
      },
    ],
  });
});

test("readCsvFile_CellOutsideTheNamedColumnsOfARowWithMistakes_IsToldBesideThem", () => {
  assert.deepEqual(problemsOf("Name of person,City\n,Goa,extra,more\n"), [
    'Line 2: "extra" stands in a column without a name. Name the column in the header line, or delete the cell.',
    'Line 2: "more" stands in a column without a name. Name the column in the header line, or delete the cell.',
    "Line 2, Name of person: Enter the name.",
    "Line 2: not a person.",
  ]);
});

test("readCsvFile_BrokenQuotes_AreRefusedWhereTheyAre", () => {
  assert.deepEqual(problemsOf('Name of person\nAsha "A"\n"Ravi\n'), [
    "Line 2: a cell holds a double quote but does not start with one; put the whole cell in double quotes and write the quote twice.",
    "Line 3: a cell opens a double quote that is never closed.",
  ]);
  assert.deepEqual(problemsOf('"Name of person\nAsha\n'), [
    "Line 1: a cell opens a double quote that is never closed.",
  ]);
});

test("readCsvFile_EmptyFileOrHeaderAlone_HoldsNoRows", () => {
  assert.deepEqual(problemsOf(""), ["The file is empty."]);
  assert.deepEqual(problemsOf("Name of person\r\n"), ["The file holds no people under its header line."]);
});

test("readCsvFile_MoreRowsThanAnImportTakes_AsksToSplitTheFile", () => {
  assert.equal(read("Name of person\na\nb\nc\n").rows.length, 3);
  assert.deepEqual(problemsOf("Name of person\na\nb\nc\nd\n"), [
    "The file holds 4 people, and an import takes at most 3. Split it into smaller files.",
  ]);
});

test("problemOfRow_WithAndWithoutColumn_NamesWhereItIs", () => {
  assert.deepEqual(problemOfRow(7, { column: "City", message: "Enter the city." }), {
    line: 7,
    text: "Line 7, City: Enter the city.",
  });
  assert.equal(problemOfRow(7, { message: "Enter the city." }).text, "Line 7: Enter the city.");
});

test("countedRows_OneAndMany_AreGroupedAsInIndia", () => {
  assert.equal(countedRows(1, layout.noun), "1 person");
  assert.equal(countedRows(0, layout.noun), "0 people");
  assert.equal(countedRows(100_000, layout.noun), "1,00,000 people");
});

test("shownCell_LongText_IsCutShort", () => {
  assert.equal(shownCell("Pune"), '"Pune"');
  assert.equal(shownCell("x".repeat(41)), `"${"x".repeat(40)}…"`);
});

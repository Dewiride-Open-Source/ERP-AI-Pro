import assert from "node:assert/strict";
import { test } from "node:test";

import { csvText, readCsvRecords } from "./csv-records.ts";

function linesAndCells(text: string): (readonly [number, readonly string[]])[] {
  return readCsvRecords(text).map((record) => {
    assert.equal(record.fault, undefined);
    return [record.line, record.cells] as const;
  });
}

test("readCsvRecords_LineBreaksOfEveryKind_CountRowsAsASpreadsheetShowsThem", () => {
  assert.deepEqual(linesAndCells("name,city\r\nAsha,Pune\n\nRavi,Goa\rMeera,Delhi"), [
    [1, ["name", "city"]],
    [2, ["Asha", "Pune"]],
    [4, ["Ravi", "Goa"]],
    [5, ["Meera", "Delhi"]],
  ]);
});

test("readCsvRecords_QuotedCell_KeepsItsCommasLineBreaksAndDoubledQuotesInOneRow", () => {
  assert.deepEqual(linesAndCells('"Desk ""A""\nnoon", "1,000" ,x\nnext\n'), [
    [1, ['Desk "A"\nnoon', "1,000", "x"]],
    [2, ["next"]],
  ]);
});

test("readCsvRecords_ByteOrderMarkAndLinesWithoutText_AreLeftOut", () => {
  assert.deepEqual(linesAndCells("\uFEFFname\r\n , ,\r\nAsha\r\n"), [
    [1, ["name"]],
    [3, ["Asha"]],
  ]);
  assert.deepEqual(readCsvRecords(""), []);
  assert.deepEqual(readCsvRecords("\uFEFF\r\n"), []);
});

test("readCsvRecords_BrokenQuotes_AreFaultsOfTheLineTheyStartOn", () => {
  assert.deepEqual(
    readCsvRecords('a,b"c\n"FBIL" noon\nfine\n"open\nstill open\n').map(({ line, fault }) => [line, fault]),
    [
      [
        1,
        "a cell holds a double quote but does not start with one; put the whole cell in double quotes and write the quote twice",
      ],
      [2, "a cell in double quotes has more text after its closing quote"],
      [3, undefined],
      [4, "a cell opens a double quote that is never closed"],
    ],
  );
});

test("csvText_Records_AreReadBackAsTheyWereWritten", () => {
  const records = [
    ["name", "Payment due, in days"],
    ['The "Corner" Shop', "Line 1\nLine 2"],
    ["Zürich", ""],
  ];

  const text = csvText(records);

  assert.equal(
    text,
    '\uFEFFname,"Payment due, in days"\r\n"The ""Corner"" Shop","Line 1\nLine 2"\r\nZürich,\r\n',
  );
  assert.deepEqual(
    readCsvRecords(text).map((record) => record.cells),
    records,
  );
});

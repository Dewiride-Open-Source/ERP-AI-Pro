import assert from "node:assert/strict";
import { test } from "node:test";

import { newClientValues } from "../../entry/forms/client.schema.ts";

import { checkedClientsFile } from "./checked-clients-file.ts";
import type { ClientsFile, ClientsFileRow } from "./clients-file.ts";

function row(line: number, legalName: string, gstin = ""): ClientsFileRow {
  return { line, client: { ...newClientValues, legalName, gstin }, place: "Maharashtra" };
}

const file: ClientsFile = {
  rows: [row(2, "New"), row(4, "Held", "27ABCDE1234F1Z5"), row(5, "Refused")],
  problems: [{ line: 3, text: "Line 3, City: Enter the city." }],
};

test("checkedClientsFile_AnswerOfTheErp_IsBroughtBackToTheLinesOfTheFile", () => {
  const checked = checkedClientsFile(file, {
    known: [{ row: 1, legalName: "Held already" }],
    problems: [{ row: 2, member: "gstin", message: "No State." }],
  });

  assert.equal(checked.rows, file.rows);
  assert.deepEqual(
    checked.added.map(({ line }) => line),
    [2],
  );
  assert.deepEqual(checked.known, [{ line: 4, gstin: "27ABCDE1234F1Z5", legalName: "Held already" }]);
  assert.deepEqual(
    checked.problems.map(({ text }) => text),
    ["Line 3, City: Enter the city.", "Line 5, GST number: No State."],
  );
});

test("checkedClientsFile_ProblemOfNoRowOrNoColumn_IsStillTold", () => {
  const checked = checkedClientsFile(file, {
    known: [],
    problems: [
      { row: 0, member: "somethingNew", message: "Refused." },
      { row: 9, member: "gstin", message: "Refused too." },
    ],
  });

  assert.deepEqual(
    checked.problems.map(({ text }) => text),
    ["Refused too.", "Line 2: Refused.", "Line 3, City: Enter the city."],
  );
});

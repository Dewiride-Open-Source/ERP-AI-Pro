import assert from "node:assert/strict";
import { test } from "node:test";

import { formMessages } from "@/shared/forms/errors/form-messages";

import { newClientValues } from "../../entry/forms/client.schema.ts";

import {
  addClientsText,
  addedClientsText,
  clientsFileSummary,
  uncheckedFileText,
  withoutGstNumberText,
} from "./clients-file-text.ts";

const added = [2, 3].map((line) => ({ line, client: newClientValues, place: undefined }));

const known = [4, 5].map((line) => ({ line, gstin: "27ABCDE1234F1Z5", legalName: "Held" }));

test("clientsFileSummary_FileWithoutMistakes_SaysWhatWillBeAddedAndWhatIsThere", () => {
  const problems = [] as const;

  assert.equal(clientsFileSummary("a.csv", { added, known: [], problems }), "a.csv holds 2 new clients.");
  assert.equal(
    clientsFileSummary("a.csv", { added: added.slice(1), known: known.slice(1), problems }),
    "a.csv holds 1 new client. 1 is there already and stays as it is.",
  );
  assert.equal(
    clientsFileSummary("a.csv", { added, known, problems }),
    "a.csv holds 2 new clients. 2 are there already and stay as they are.",
  );
  assert.equal(
    clientsFileSummary("a.csv", { added: [], known, problems }),
    "Every client of a.csv is there already, so there is nothing to add.",
  );
});

test("clientsFileSummary_FileWithMistakes_SaysNothingOfAdding", () => {
  assert.equal(
    clientsFileSummary("a.csv", { added, known, problems: [{ line: 6, text: "Line 6: x" }] }),
    "a.csv has 1 problem, so it cannot be imported yet. Correct it in the file, then choose it again.",
  );
});

test("withoutGstNumberText_NewClientsWithoutANumber_SaysTheErpCannotKnowThemAgain", () => {
  assert.equal(withoutGstNumberText(0), undefined);
  assert.equal(
    withoutGstNumberText(1),
    "1 of the new clients has no GST number, so the ERP cannot tell whether it is there already. If it is, delete its line and choose the file again.",
  );
  assert.equal(
    withoutGstNumberText(2),
    "2 of the new clients have no GST number, so the ERP cannot tell whether they are there already. If they are, delete their lines and choose the file again.",
  );
});

test("addedClientsText_AddedAndLeftAlone_SaysHowManyOfEach", () => {
  assert.equal(addedClientsText(12, 0), "Added 12 clients.");
  assert.equal(addedClientsText(1, 1), "Added 1 client. 1 was there already and was left as it was.");
  assert.equal(addedClientsText(0, 3), "Added no clients. 3 were there already and were left as they were.");
});

test("addClientsText_Clients_CountsThem", () => {
  assert.equal(addClientsText(1), "Add 1 client");
  assert.equal(addClientsText(500), "Add 500 clients");
});

test("uncheckedFileText_WithAndWithoutReference_SaysWhyAndWhatToQuote", () => {
  assert.equal(uncheckedFileText("a.csv", "Try again.", undefined), "a.csv could not be checked. Try again.");
  assert.equal(
    uncheckedFileText("a.csv", "Try again.", "4bf9"),
    "a.csv could not be checked. Try again. Reference: 4bf9",
  );
});

test("uncheckedFileText_MessageThatSpeaksOfSendingAForm_AsksToChooseTheFileAgain", () => {
  assert.equal(
    uncheckedFileText("a.csv", formMessages.pageOutOfDate, undefined),
    "a.csv could not be checked. This page is out of date. Reload it, then choose the file again.",
  );
  assert.equal(
    uncheckedFileText("a.csv", formMessages.notSent, undefined),
    "a.csv could not be checked. Choose it again.",
  );
});

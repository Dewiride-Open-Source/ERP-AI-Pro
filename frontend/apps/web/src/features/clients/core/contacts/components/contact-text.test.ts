import assert from "node:assert/strict";
import { test } from "node:test";

import {
  contactDeletion,
  contactForTexts,
  contactRecords,
  purposeChoices,
  type ContactRecord,
} from "./contact-text.ts";

const id = "0199a5b2-6f0e-7c44-9a5d-3f7f0d6c1b2b";

test("contactRecords_AContact_HoldsWhatTheListShowsWithItsPurposesInTheOrderOfTheForm", () => {
  const expected: ContactRecord = {
    id,
    name: "Meera Shah",
    jobTitle: undefined,
    contactFor: ["invoices", "agreements"],
    workEmail: "meera.shah@example.com",
    phoneNumber: undefined,
    version: "AAAAAAAAB9E=",
  };

  assert.deepEqual(
    contactRecords([
      {
        id,
        name: "Meera Shah",
        jobTitle: null,
        contactFor: ["agreements", "invoices"],
        workEmail: "meera.shah@example.com",
        phoneNumber: null,
        version: "AAAAAAAAB9E=",
      },
    ]),
    [expected],
  );
});

test("contactRecords_AContactWithoutAnIdOrAName_IsLeftOut", () => {
  assert.deepEqual(
    contactRecords([
      { id: null, name: "Meera Shah" },
      { id, name: "" },
    ]),
    [],
  );
});

test("contactForTexts_ThePurposesTicked_ReadAsTheFormNamesThem", () => {
  assert.deepEqual(contactForTexts(["invoices", "work", "agreements"]), [
    "Invoices and payments",
    "The work itself",
    "Signing agreements",
  ]);
  assert.deepEqual(
    purposeChoices.map(({ label }) => label),
    contactForTexts(["invoices", "work", "agreements"]),
  );
});

test("contactForTexts_NothingTicked_IsAGeneralContact", () => {
  assert.deepEqual(contactForTexts([]), ["General contact"]);
});

test("contactDeletion_AContact_IsNamedInTheQuestion", () => {
  const question = contactDeletion("Meera Shah");

  assert.equal(question.title, "Delete Meera Shah?");
  assert.equal(question.done, "Deleted Meera Shah.");
});

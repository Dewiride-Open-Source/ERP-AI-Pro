import assert from "node:assert/strict";
import { test } from "node:test";

import { nameKey, searchText } from "./search-text.ts";

test("searchText_AccentsCaseAndOuterSpaces_AreRemoved", () => {
  assert.equal(searchText("  Café  "), "cafe");
  assert.equal(searchText("ÉLAN"), "elan");
});

test("nameKey_CaseAccentsSpacesAndPunctuation_MakeNoDifference", () => {
  assert.equal(nameKey(" Côte d’Ivoire "), nameKey("cote d'ivoire"));
  assert.equal(nameKey("PIN or postal-code:"), "pinorpostalcode");
  assert.equal(nameKey("Address line 1"), "addressline1");
  assert.equal(nameKey("—"), "");
});

test("nameKey_AmpersandAndTheWordAnd_AreTheSame", () => {
  assert.equal(nameKey("Jammu & Kashmir"), nameKey("Jammu and Kashmir"));
  assert.equal(nameKey("Jammu&Kashmir"), nameKey("Jammu and Kashmir"));
});

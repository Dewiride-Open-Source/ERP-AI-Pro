import assert from "node:assert/strict";
import { test } from "node:test";

import { clientRows, placeOf } from "./client-rows.ts";

const id = "0190a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a5b";

test("clientRows_AClient_HoldsWhatTheListShows", () => {
  assert.deepEqual(
    clientRows([
      {
        id,
        legalName: "Nair Textiles Private Limited",
        tradeName: null,
        kind: "registered",
        gstin: "29ABCDE1234F1Z5",
        stateCode: "29",
        stateName: "Karnataka",
        countryCode: "IN",
        countryName: "India",
        paymentDays: 0,
        status: "active",
      },
    ]),
    [
      {
        id,
        legalName: "Nair Textiles Private Limited",
        tradeName: undefined,
        kind: "registered",
        gstin: "29ABCDE1234F1Z5",
        place: "Karnataka",
        paymentDays: 0,
        status: "active",
      },
    ],
  );
});

test("clientRows_AClientWithoutAnIdOrName_IsLeftOut", () => {
  assert.deepEqual(clientRows([{ id }, { legalName: "Nair Textiles Private Limited" }]), []);
});

test("placeOf_AClientOutsideIndia_IsItsCountry", () => {
  assert.equal(
    placeOf({ stateCode: null, countryCode: "US", countryName: "United States" }),
    "United States",
  );
});

test("placeOf_ACodeWithoutANameToday_IsTheCode", () => {
  assert.equal(placeOf({ stateCode: "26", stateName: null, countryCode: "IN", countryName: "India" }), "26");
  assert.equal(placeOf({ countryCode: "AN" }), "AN");
  assert.equal(placeOf({}), undefined);
});

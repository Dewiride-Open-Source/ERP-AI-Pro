import assert from "node:assert/strict";
import { test } from "node:test";

import { referenceCodes, type ReferenceCodes } from "./reference-codes.ts";
import type { CountryItem, CurrencyItem, IndianStateItem, ListRead } from "./reference-options.ts";

const countries: ListRead<CountryItem> = {
  status: "read",
  items: [
    { code: "AE", name: "United Arab Emirates" },
    { code: "CI", name: "Côte d'Ivoire" },
    { code: "DE", name: "Germany" },
    { code: "GB", name: "United Kingdom of Great Britain and Northern Ireland" },
    { code: "IN", name: "India" },
    { code: "KR", name: "Korea, Republic of" },
    { code: "US", name: "United States of America" },
  ],
};

const indianStates: ListRead<IndianStateItem> = {
  status: "read",
  items: [
    state("01", "Jammu and Kashmir"),
    state("07", "Delhi"),
    { ...state("25", "Daman and Diu"), validUntil: "2020-01-25" },
    state("27", "Maharashtra"),
  ],
};

const currencies: ListRead<CurrencyItem> = {
  status: "read",
  items: [{ code: "USD", name: "US Dollar", minorUnits: 2 }],
};

const today = "2026-12-27";

function state(gstCode: string, name: string): IndianStateItem {
  return { gstCode, name, kind: "state", validFrom: "2017-07-01", validUntil: null };
}

function codes(): ReferenceCodes {
  const read = referenceCodes({ countries, indianStates, currencies, today });
  assert.ok(read);
  return read;
}

test("stateOf_NameCodeOrBoth_FindsTheState", () => {
  const { stateOf } = codes();

  for (const text of [
    "Maharashtra",
    " MAHARASHTRA ",
    "27",
    "27 Maharashtra",
    "27-Maharashtra",
    "Maharashtra (27)",
  ])
    assert.deepEqual(stateOf(text), { code: "27", name: "Maharashtra" }, text);
  assert.equal(stateOf("Jammu & Kashmir")?.code, "01");
});

test("stateOf_CodeWithoutItsLeadingZero_FindsTheState", () => {
  assert.deepEqual(codes().stateOf("7"), { code: "07", name: "Delhi" });
  assert.deepEqual(codes().stateOf("07"), { code: "07", name: "Delhi" });
});

test("stateOf_NameAndCodeOfTwoStatesNoStateOrOneOfThePast_FindsNone", () => {
  const { stateOf } = codes();

  for (const text of ["27 Delhi", "Maharastra", "99", "Daman and Diu", "25", "", " - "])
    assert.equal(stateOf(text), undefined, text);
});

test("countryOf_CodeListedNameCommonNameOrEverydayName_FindsTheCountry", () => {
  const { countryOf } = codes();
  const expected = {
    US: ["US", "us", "United States of America", "united states", "USA", "U.S.A."],
    GB: ["GB", "United Kingdom", "UK", "U.K."],
    AE: ["UAE", "United Arab Emirates"],
    KR: ["South Korea", "Korea, Republic of"],
    CI: ["Cote d'Ivoire", "Côte d’Ivoire"],
    DE: ["Germany"],
  };

  for (const [code, names] of Object.entries(expected))
    for (const name of names) assert.equal(countryOf(name)?.code, code, name);
  assert.equal(countryOf("USA")?.name, "United States of America");
});

test("countryOf_NoCountryOfTheList_FindsNone", () => {
  for (const text of ["Atlantis", "FR", "France", ""]) assert.equal(codes().countryOf(text), undefined, text);
});

test("currencyOf_CodeOfTheListInAnyCase_IsTheCode", () => {
  const { currencyOf } = codes();

  assert.equal(currencyOf(" usd "), "USD");
  for (const text of ["XYZ", "Dollar", ""]) assert.equal(currencyOf(text), undefined, text);
});

test("referenceCodes_ListThatWasNotRead_GivesNoCodes", () => {
  const failed = { status: "failed" } as const;
  const disabled = { status: "disabled" } as const;

  assert.equal(referenceCodes({ countries: failed, indianStates, currencies, today }), undefined);
  assert.equal(referenceCodes({ countries, indianStates: disabled, currencies, today }), undefined);
  assert.equal(referenceCodes({ countries, indianStates, currencies: failed, today }), undefined);
});

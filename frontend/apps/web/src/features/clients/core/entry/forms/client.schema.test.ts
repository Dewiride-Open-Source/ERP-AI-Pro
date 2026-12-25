import assert from "node:assert/strict";
import { test } from "node:test";

import { formMessages } from "@/shared/forms/errors/form-messages";
import { emailMalformed, phoneNumberMalformed } from "@/shared/forms/schemas/contact-details";

import {
  changeClientSchema,
  changeClientValues,
  newClientSchema,
  newClientValues,
  stateCodeOf,
  textMaxLength,
  type ClientValues,
} from "./client.schema.ts";

const registered: ClientValues = {
  ...newClientValues,
  gstin: "27AAPFU0939F1ZV",
  legalName: "Meridian Textiles Private Limited",
  addressLine1: "14 Mill Road",
  city: "Mumbai",
  postalCode: "400013",
};

const unregistered: ClientValues = {
  ...registered,
  kind: "unregistered",
  gstin: "",
  stateCode: "29",
  city: "Bengaluru",
  postalCode: "560001",
};

const overseas: ClientValues = {
  ...registered,
  kind: "overseas",
  gstin: "",
  city: "Austin",
  postalCode: "78701",
  countryCode: "US",
  currency: "USD",
};

const recordId = "0199a5b2-6f0e-7c44-9a5d-3f7f0d6c1b2a";

function messagesOf(values: Partial<Record<keyof ClientValues, unknown>>): Record<string, string[]> {
  const parsed = newClientSchema.safeParse(values);
  if (parsed.success) return {};
  const messages: Record<string, string[]> = {};
  for (const { path, message } of parsed.error.issues) {
    (messages[path.join(".")] ??= []).push(message);
  }
  return messages;
}

test("newClientSchema_ABusinessWithAGstin_IsTidiedAndNeedsNoState", () => {
  const parsed = newClientSchema.parse({
    ...registered,
    gstin: " 27aapfu 0939f1zv ",
    legalName: "  Meridian Textiles Private Limited ",
    postalCode: "400 013",
    tan: "mumm12345b",
  });

  assert.deepEqual(parsed, {
    kind: "registered",
    gstin: "27AAPFU0939F1ZV",
    legalName: "Meridian Textiles Private Limited",
    tradeName: undefined,
    addressLine1: "14 Mill Road",
    addressLine2: undefined,
    city: "Mumbai",
    stateCode: undefined,
    postalCode: "400013",
    countryCode: undefined,
    invoiceEmail: undefined,
    phoneNumber: undefined,
    currency: undefined,
    paymentDays: 30,
    tan: "MUMM12345B",
  });
});

test("newClientSchema_ASezUnit_NeedsAGstin", () => {
  assert.equal(newClientSchema.safeParse({ ...registered, kind: "specialEconomicZone" }).success, true);
  assert.deepEqual(messagesOf({ ...registered, kind: "specialEconomicZone", gstin: "" }), {
    gstin: ["Enter the GSTIN."],
  });
});

test("newClientSchema_AClientInIndiaWithoutAGstin_NeedsItsState", () => {
  const parsed = newClientSchema.parse(unregistered);

  assert.equal(parsed.stateCode, "29");
  assert.equal(parsed.gstin, undefined);
  assert.deepEqual(messagesOf({ ...unregistered, stateCode: "" }), {
    stateCode: ["Choose the State or Union Territory."],
  });
});

test("newClientSchema_AClientOutsideIndia_HasACountryAndACurrencyAndNeedsNoPostalCode", () => {
  const parsed = newClientSchema.parse({ ...overseas, postalCode: "" });

  assert.equal(parsed.countryCode, "US");
  assert.equal(parsed.currency, "USD");
  assert.equal(parsed.postalCode, undefined);
  assert.deepEqual(messagesOf({ ...overseas, countryCode: "", currency: "" }), {
    countryCode: ["Choose the country."],
    currency: ["Choose the currency."],
  });
  assert.deepEqual(messagesOf({ ...overseas, countryCode: "IN" }), {
    countryCode: ["Choose a country outside India."],
  });
});

test("newClientSchema_BoxesTheKindDoesNotHave_AreNeitherCheckedNorSent", () => {
  const leftovers = {
    gstin: "not a number",
    stateCode: "29",
    countryCode: "US",
    currency: "USD",
    tan: "not a TAN",
  };

  const abroad = newClientSchema.parse({ ...overseas, ...leftovers });
  assert.deepEqual([abroad.gstin, abroad.stateCode, abroad.tan], [undefined, undefined, undefined]);

  const inIndia = newClientSchema.parse({ ...unregistered, ...leftovers, tan: "" });
  assert.deepEqual([inIndia.gstin, inIndia.countryCode, inIndia.currency], [undefined, undefined, undefined]);
});

test("newClientSchema_AnEmptyForm_AsksForEveryRequiredBoxAtOnce", () => {
  assert.deepEqual(messagesOf({ ...newClientValues, paymentDays: "" }), {
    gstin: ["Enter the GSTIN."],
    legalName: ["Enter the legal name."],
    addressLine1: ["Enter the first line of the address."],
    city: ["Enter the city."],
    postalCode: ["Enter the PIN code."],
    paymentDays: ["Enter the days until payment is due."],
  });
});

test("newClientSchema_AMalformedPinCode_IsRefused", () => {
  for (const postalCode of ["40001", "4000131", "040001", "40001A"]) {
    assert.deepEqual(messagesOf({ ...registered, postalCode }), {
      postalCode: ["Enter a 6-digit PIN code that does not start with 0."],
    });
  }
});

test("newClientSchema_AMalformedPostalCodeAbroad_IsRefused", () => {
  for (const postalCode of [" SW1A 1AA ", "SW1A\u00a01AA", "SW1A \t 1AA"]) {
    assert.equal(newClientSchema.parse({ ...overseas, postalCode }).postalCode, "SW1A 1AA");
  }
  assert.deepEqual(messagesOf({ ...overseas, postalCode: "SW1A_1AA" }), {
    postalCode: ["Use letters, digits, spaces and hyphens."],
  });
  assert.deepEqual(messagesOf({ ...overseas, postalCode: "1".repeat(17) }), {
    postalCode: ["Use 16 characters or fewer."],
  });
});

test("newClientSchema_PaymentDays_AreAWholeNumberUpToAYear", () => {
  for (const [typed, days] of [
    ["0", 0],
    [" 45 ", 45],
    ["365", 365],
  ] as const) {
    assert.equal(newClientSchema.parse({ ...registered, paymentDays: typed }).paymentDays, days);
  }
  for (const typed of ["366", "-1", "1.5", "thirty", "1000"]) {
    assert.deepEqual(messagesOf({ ...registered, paymentDays: typed }), {
      paymentDays: ["Enter a whole number of days from 0 to 365."],
    });
  }
});

test("newClientSchema_MalformedOptionalBoxes_AreRefused", () => {
  assert.deepEqual(
    messagesOf({
      ...registered,
      tradeName: "x".repeat(textMaxLength + 1),
      invoiceEmail: "accounts",
      phoneNumber: "12345",
      tan: "MUM12345B",
    }),
    {
      tradeName: ["Use 100 characters or fewer."],
      invoiceEmail: [emailMalformed],
      phoneNumber: [phoneNumberMalformed],
      tan: ["Enter a 10-character TAN: four letters, five digits, then a letter."],
    },
  );
});

test("newClientSchema_ALandline_IsAPhoneNumberOfAClient", () => {
  assert.equal(
    newClientSchema.parse({ ...registered, phoneNumber: "(022) 2345-6789" }).phoneNumber,
    "(022) 2345-6789",
  );
});

test("newClientSchema_AnUnknownKindOrAMissingBox_IsRefused", () => {
  assert.deepEqual(messagesOf({ ...registered, kind: "partner" }), { kind: ["Choose the kind of client."] });
  assert.deepEqual(messagesOf({ ...registered, city: undefined }), { city: [formMessages.pageOutOfDate] });
});

test("changeClientValues_AClientInIndia_FillsEveryBoxItHasAndLeavesItsCountryAndCurrencyEmpty", () => {
  const values = changeClientValues({
    id: recordId,
    kind: "registered",
    gstin: "27AAPFU0939F1ZV",
    legalName: "Meridian Textiles Private Limited",
    tradeName: "Meridian",
    addressLine1: "14 Mill Road",
    addressLine2: "Second floor",
    city: "Mumbai",
    stateCode: "27",
    postalCode: "400013",
    countryCode: "IN",
    invoiceEmail: "accounts@example.com",
    phoneNumber: "+912223456789",
    currency: "INR",
    paymentDays: 0,
    tan: "MUMM12345B",
    version: "AAAAAAAAB9E=",
  });

  assert.deepEqual(values, {
    ...registered,
    id: recordId,
    tradeName: "Meridian",
    addressLine2: "Second floor",
    stateCode: "27",
    invoiceEmail: "accounts@example.com",
    phoneNumber: "+912223456789",
    paymentDays: "0",
    tan: "MUMM12345B",
    version: "AAAAAAAAB9E=",
  });
});

test("changeClientValues_AClientOutsideIndia_KeepsItsCountryAndCurrency", () => {
  const values = changeClientValues({ id: recordId, kind: "overseas", countryCode: "US", currency: "USD" });

  assert.deepEqual([values.kind, values.countryCode, values.currency], ["overseas", "US", "USD"]);
});

test("changeClientSchema_WithoutTheClientItsVersionBelongsTo_IsRefused", () => {
  const values = { ...registered, id: recordId, version: "AAAAAAAAB9E=" };

  assert.equal(changeClientSchema.parse(values).id, recordId);
  assert.equal(changeClientSchema.parse(values).version, "AAAAAAAAB9E=");
  for (const broken of [
    { ...values, id: "1" },
    { ...values, version: "" },
  ]) {
    const parsed = changeClientSchema.safeParse(broken);
    assert.equal(parsed.success, false);
    assert.deepEqual(
      parsed.error?.issues.map((issue) => issue.message),
      [formMessages.pageOutOfDate],
    );
  }
});

test("stateCodeOf_TheFirstTwoDigitsOfAGstin_AreItsState", () => {
  assert.equal(stateCodeOf("27AAPFU0939F1ZV"), "27");
  assert.equal(stateCodeOf("07"), "07");
  for (const unfinished of ["", "2", "2A", "AB"]) assert.equal(stateCodeOf(unfinished), null);
});

import assert from "node:assert/strict";
import { test } from "node:test";

import { formMessages } from "@/shared/forms/errors/form-messages";
import { emailMalformed, phoneNumberMalformed } from "@/shared/forms/schemas/contact-details";

import { textMaxLength } from "../../entry/forms/client.schema.ts";

import {
  changeContactSchema,
  changeContactValues,
  emailOrPhoneMissing,
  newContactSchema,
  newContactValues,
  type ContactValues,
} from "./contact.schema.ts";

const clientId = "0199a5b2-6f0e-7c44-9a5d-3f7f0d6c1b2a";

const contactId = "0199a5b2-6f0e-7c44-9a5d-3f7f0d6c1b2b";

const meera: ContactValues = {
  clientId,
  name: "Meera Shah",
  jobTitle: "Accounts manager",
  contactFor: ["invoices", "agreements"],
  workEmail: "meera.shah@example.com",
  phoneNumber: "+91 98200 12345",
};

function messagesOf(values: Partial<Record<keyof ContactValues, unknown>>): Record<string, string[]> {
  const parsed = newContactSchema.safeParse(values);
  if (parsed.success) return {};
  const messages: Record<string, string[]> = {};
  for (const { path, message } of parsed.error.issues) {
    (messages[path.join(".")] ??= []).push(message);
  }
  return messages;
}

test("newContactSchema_EveryBoxFilled_IsTidied", () => {
  assert.deepEqual(
    newContactSchema.parse({ ...meera, name: "  Meera Shah ", workEmail: " meera.shah@example.com " }),
    meera,
  );
});

test("newContactSchema_ANameWithAnEmailOrAPhoneNumberAlone_IsEnough", () => {
  const bare = { ...newContactValues(clientId), name: "Meera Shah" };

  assert.deepEqual(messagesOf({ ...bare, workEmail: "meera.shah@example.com" }), {});
  assert.deepEqual(messagesOf({ ...bare, phoneNumber: "022 2345 6789" }), {});
});

test("newContactSchema_BoxesLeftEmpty_AreNotGiven", () => {
  const parsed = newContactSchema.parse({ ...meera, jobTitle: " ", contactFor: [], phoneNumber: "" });

  assert.equal(parsed.jobTitle, undefined);
  assert.deepEqual(parsed.contactFor, []);
  assert.equal(parsed.phoneNumber, undefined);
});

test("newContactSchema_NothingEntered_AsksForTheNameAndForAPhoneNumberOrAnEmail", () => {
  assert.deepEqual(messagesOf(newContactValues(clientId)), {
    name: ["Enter the contact's name."],
    phoneNumber: [emailOrPhoneMissing],
  });
});

test("newContactSchema_AMalformedEmailOrPhoneNumber_IsRefusedBesideItsBoxAlone", () => {
  assert.deepEqual(messagesOf({ ...meera, workEmail: "meera", phoneNumber: "" }), {
    workEmail: [emailMalformed],
  });
  assert.deepEqual(messagesOf({ ...meera, workEmail: "", phoneNumber: "12345" }), {
    phoneNumber: [phoneNumberMalformed],
  });
});

test("newContactSchema_ANameOrAJobTitleThatIsTooLong_IsRefusedBesideItsBox", () => {
  const tooLong = "a".repeat(textMaxLength + 1);

  assert.deepEqual(messagesOf({ ...meera, name: tooLong, jobTitle: tooLong }), {
    name: [`Use ${textMaxLength} characters or fewer.`],
    jobTitle: [`Use ${textMaxLength} characters or fewer.`],
  });
});

test("newContactSchema_APurposeTheErpDoesNotHave_MeansThePageIsOutOfDate", () => {
  assert.deepEqual(messagesOf({ ...meera, contactFor: ["invoices", "payroll"] }), {
    "contactFor.1": [formMessages.pageOutOfDate],
  });
});

test("changeContactValues_AContact_FillsTheFormTheChangeStartsFrom", () => {
  const values = changeContactValues(clientId, {
    id: contactId,
    name: "Meera Shah",
    jobTitle: undefined,
    contactFor: ["work"],
    workEmail: "meera.shah@example.com",
    phoneNumber: undefined,
    version: "AAAAAAAAB9E=",
  });

  assert.deepEqual(values, {
    clientId,
    id: contactId,
    name: "Meera Shah",
    jobTitle: "",
    contactFor: ["work"],
    workEmail: "meera.shah@example.com",
    phoneNumber: "",
    version: "AAAAAAAAB9E=",
  });
  assert.equal(changeContactSchema.safeParse(values).success, true);
});

test("changeContactSchema_TheEmailTakenAwayFromAContactWithoutAPhoneNumber_IsRefused", () => {
  const parsed = changeContactSchema.safeParse({
    ...meera,
    id: contactId,
    version: "AAAAAAAAB9E=",
    workEmail: "",
    phoneNumber: "",
  });

  assert.deepEqual(
    parsed.error?.issues.map(({ path, message }) => [path.join("."), message]),
    [["phoneNumber", emailOrPhoneMissing]],
  );
});

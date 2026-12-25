import assert from "node:assert/strict";
import { test } from "node:test";

import type { z } from "zod";

import {
  emailMalformed,
  emailMaxLength,
  isPhoneNumber,
  mobileNumberMalformed,
  optionalEmail,
  optionalPhoneNumber,
  phoneNumberMalformed,
  phoneNumberMaxLength,
} from "./contact-details.ts";

const landline = "(022) 2345-6789";

function messages(schema: z.ZodType, value: unknown): string[] {
  const result = schema.safeParse(value);
  return result.success ? [] : result.error.issues.map((issue) => issue.message);
}

test("isPhoneNumber_NumbersTheApiAccepts_AreAccepted", () => {
  for (const number of [
    "9876543210",
    "09876543210",
    "98765 43210",
    "(98765) 43-210",
    "+91 98765 43210",
    "+44 20 7946 0958",
    "+1 (415) 555-0100",
    "+12345678",
    "+123456789012345",
  ]) {
    assert.equal(isPhoneNumber(number, { landlines: false }), true, number);
    assert.equal(isPhoneNumber(number, { landlines: true }), true, number);
  }
});

test("isPhoneNumber_NumbersTheApiRefuses_AreRefused", () => {
  for (const number of [
    "987654321",
    "98765432101",
    "0076543210",
    "9876543210 ext 2",
    "98765+43210",
    "++919876543210",
    "+91+9876543210",
    "+1234567",
    "+1234567890123456",
    "+0123456789",
    "",
  ]) {
    assert.equal(isPhoneNumber(number, { landlines: false }), false, number);
    assert.equal(isPhoneNumber(number, { landlines: true }), false, number);
  }
});

test("isPhoneNumber_AnIndianLandline_IsAcceptedOnlyWhereLandlinesAre", () => {
  for (const number of [landline, "2223456789", "1141234567", "5876543210"]) {
    assert.equal(isPhoneNumber(number, { landlines: true }), true, number);
    assert.equal(isPhoneNumber(number, { landlines: false }), false, number);
  }
});

test("optionalPhoneNumber_TypedNumber_IsTrimmedAndABlankOneLeftOut", () => {
  const schema = optionalPhoneNumber({ landlines: true });

  assert.equal(schema.parse(`  ${landline} `), landline);
  assert.equal(schema.parse("   "), undefined);
  assert.equal(schema.parse(""), undefined);
});

test("optionalPhoneNumber_RefusedNumber_SaysWhichNumbersTheFieldTakes", () => {
  assert.deepEqual(messages(optionalPhoneNumber({ landlines: false }), "12345"), [mobileNumberMalformed]);
  assert.deepEqual(messages(optionalPhoneNumber({ landlines: true }), "12345"), [phoneNumberMalformed]);
  assert.deepEqual(messages(optionalPhoneNumber({ landlines: true }), "9".repeat(phoneNumberMaxLength + 1)), [
    `Use ${phoneNumberMaxLength} characters or fewer.`,
  ]);
});

test("optionalEmail_TypedAddress_IsTrimmedAndABlankOneLeftOut", () => {
  assert.equal(optionalEmail().parse(" Accounts@Example.com "), "Accounts@Example.com");
  assert.equal(optionalEmail().parse("  "), undefined);
});

test("optionalEmail_RefusedAddress_AsksForOneAddress", () => {
  for (const address of [
    "accounts",
    "accounts@example",
    "a@example.com, b@example.com",
    "A <a@example.com>",
  ]) {
    assert.deepEqual(messages(optionalEmail(), address), [emailMalformed], address);
  }
  assert.deepEqual(messages(optionalEmail(), `${"a".repeat(emailMaxLength)}@example.com`), [
    `Use ${emailMaxLength} characters or fewer.`,
  ]);
});

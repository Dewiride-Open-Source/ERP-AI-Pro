import { z } from "zod";

import { optionalInput } from "./field-schemas.ts";

export interface PhoneNumberRule {
  readonly landlines: boolean;
}

export const emailMaxLength = 254;

export const phoneNumberMaxLength = 32;

export const emailMalformed = "Enter one email address, such as accounts@example.com.";

export const mobileNumberMalformed =
  "Enter a phone number with + and the country code, such as +44 20 7946 0958, or a 10-digit Indian mobile number.";

export const phoneNumberMalformed =
  "Enter a phone number with + and the country code, such as +44 20 7946 0958, or a 10-digit Indian number with its area code.";

const phoneNumberCharacters = /^\+?[0-9 ()-]*$/;

const indianCountryCode = "91";

// The API's rule for a phone number, applied before anything is sent: an international number is + and its country code
// and has 8 to 15 digits (ITU-T Recommendation E.164); one without them is an Indian number of ten digits, with or without
// a leading 0, as the national numbering plan of India writes them, whose mobile numbers start with 6, 7, 8 or 9.
export function isPhoneNumber(text: string, { landlines }: PhoneNumberRule): boolean {
  const value = text.trim();
  if (!phoneNumberCharacters.test(value)) return false;
  let digits = value.replace(/[^0-9]/g, "");
  if (!value.startsWith("+")) {
    if (digits.length === 11 && digits.startsWith("0")) digits = digits.slice(1);
    if (digits.length !== 10 || digits < (landlines ? "1" : "6")) return false;
    digits = `${indianCountryCode}${digits}`;
  }
  return digits.length >= 8 && digits.length <= 15 && !digits.startsWith("0");
}

export function optionalPhoneNumber(rule: PhoneNumberRule) {
  return optionalInput(
    z
      .string()
      .trim()
      .max(phoneNumberMaxLength, { error: `Use ${phoneNumberMaxLength} characters or fewer.`, abort: true })
      .refine((value) => isPhoneNumber(value, rule), {
        error: rule.landlines ? phoneNumberMalformed : mobileNumberMalformed,
      }),
  );
}

export function optionalEmail() {
  return optionalInput(
    z
      .string()
      .trim()
      .max(emailMaxLength, { error: `Use ${emailMaxLength} characters or fewer.`, abort: true })
      .pipe(z.email({ error: emailMalformed })),
  );
}

import { z } from "zod";

import type { ProblemMessages } from "@/shared/forms/errors/problem-to-form-state";

import type { LetterOfUndertaking } from "../../gst-registration/components/gst-registration.ts";
import { versionSchema } from "../../gst-registration/forms/gst-number.schema.ts";
import { lettersNeedNumber } from "../components/letter-text.ts";

export const letterNumberMaxLength = 50;

const numberMissing = "Enter the number of the LUT.";

const numberMalformed = `Use at most ${letterNumberMaxLength} letters, digits, slashes and hyphens.`;

const yearMissing = "Choose the financial year.";

export const financialYearSchema = z
  .string({ error: yearMissing })
  .regex(/^\d{4}-\d{2}$/, { error: yearMissing });

// People copy the number in groups and in either case, as the API takes it.
const letterNumberSchema = z
  .string({ error: numberMissing })
  .overwrite((value) => value.replace(/\s/g, "").toUpperCase())
  .min(1, { error: numberMissing, abort: true })
  .max(letterNumberMaxLength, { error: numberMalformed, abort: true })
  .regex(/^[0-9A-Z/-]+$/, { error: numberMalformed });

export const newLetterSchema = z.object({ financialYear: financialYearSchema, number: letterNumberSchema });

export const changeLetterSchema = newLetterSchema.extend({ version: versionSchema });

export type NewLetterValues = z.input<typeof newLetterSchema>;

export type ChangeLetterValues = z.input<typeof changeLetterSchema>;

// The LUT people come to add is the one of the current financial year.
export function newLetterValues(years: readonly string[], currentYear: string): NewLetterValues {
  return { financialYear: years.includes(currentYear) ? currentYear : (years[0] ?? ""), number: "" };
}

export function changeLetterValues({
  financialYear,
  number,
  version,
}: LetterOfUndertaking): ChangeLetterValues {
  return { financialYear, number, version };
}

export const newLetterProblemMessages: ProblemMessages = {
  "concurrency.conflict":
    "Someone else added the LUT for that financial year after the page was loaded. Reload the page to see it.",
  "letter-of-undertaking.no-registration": lettersNeedNumber,
};

export const changeLetterProblemMessages: ProblemMessages = {
  "concurrency.conflict":
    "Someone else changed this LUT after the page was loaded. Reload the page, then try again.",
  "letter-of-undertaking.not-found":
    "Someone else deleted this LUT. Reload the page to see the LUTs as they are now.",
};

export const letterDeletionProblemMessages: ProblemMessages = {
  "concurrency.conflict": "Someone else changed this LUT at the same moment. Try again.",
};

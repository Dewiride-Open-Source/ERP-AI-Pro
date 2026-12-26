import { z } from "zod";

import { formMessages } from "@/shared/forms/errors/form-messages";
import type { ProblemMessages } from "@/shared/forms/errors/problem-to-form-state";
import { gstinSchema } from "@/shared/forms/schemas/indian-identifiers";

import type { GstNumber } from "../components/gst-registration.ts";

const versionMaxLength = 64;

export const versionSchema = z
  .string({ error: formMessages.pageOutOfDate })
  .min(1, { error: formMessages.pageOutOfDate })
  .max(versionMaxLength, { error: formMessages.pageOutOfDate });

export const newGstNumberSchema = z.object({ gstin: gstinSchema });

export const changeGstNumberSchema = newGstNumberSchema.extend({ version: versionSchema });

export type NewGstNumberValues = z.input<typeof newGstNumberSchema>;

export type ChangeGstNumberValues = z.input<typeof changeGstNumberSchema>;

export const newGstNumberValues: NewGstNumberValues = { gstin: "" };

export function changeGstNumberValues({ gstin, version }: GstNumber): ChangeGstNumberValues {
  return { gstin, version };
}

export const newGstNumberProblemMessages: ProblemMessages = {
  "concurrency.conflict":
    "Someone else entered the company's GST number after the page was loaded. Reload the page to see it.",
};

export const changeGstNumberProblemMessages: ProblemMessages = {
  "concurrency.conflict":
    "Someone else changed the company's GST number after the page was loaded. Reload the page, then try again.",
};

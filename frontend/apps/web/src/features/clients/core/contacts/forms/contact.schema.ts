import type { ContactPurpose } from "@dewiride/erp-api-client";
import { z } from "zod";

import { formMessages } from "@/shared/forms/errors/form-messages";
import type { ProblemFields, ProblemMessages } from "@/shared/forms/errors/problem-to-form-state";
import { optionalEmail, optionalPhoneNumber } from "@/shared/forms/schemas/contact-details";
import { requiredText } from "@/shared/forms/schemas/field-schemas";

import {
  clientIdSchema,
  clientVersionSchema,
  optionalText,
  textMaxLength,
} from "../../entry/forms/client.schema.ts";

export const contactPurposes: readonly ContactPurpose[] = ["invoices", "work", "agreements"];

export const contactIdSchema = z.uuid({ error: formMessages.pageOutOfDate });

export const emailOrPhoneMissing = "Enter a phone number or a work email.";

const details = z.object({
  clientId: clientIdSchema,
  name: requiredText(textMaxLength, { required: "Enter the contact's name." }),
  jobTitle: optionalText(),
  contactFor: z.array(z.enum(contactPurposes, { error: formMessages.pageOutOfDate }), {
    error: formMessages.pageOutOfDate,
  }),
  workEmail: optionalEmail(),
  phoneNumber: optionalPhoneNumber({ landlines: true }),
});

// A malformed email or phone number is one the person entered, so the rule that asks for one of them waits until both boxes
// are well formed or empty.
const emailOrPhone = {
  path: ["phoneNumber"],
  error: emailOrPhoneMissing,
  when: ({ issues }: z.core.ParsePayload) =>
    !issues.some(
      ({ path }) => path?.length === 0 || path?.[0] === "workEmail" || path?.[0] === "phoneNumber",
    ),
};

function hasEmailOrPhone({
  workEmail,
  phoneNumber,
}: Pick<z.output<typeof details>, "workEmail" | "phoneNumber">): boolean {
  return workEmail !== undefined || phoneNumber !== undefined;
}

export const newContactSchema = details.refine(hasEmailOrPhone, emailOrPhone);

export const changeContactSchema = details
  .extend({ id: contactIdSchema, version: clientVersionSchema })
  .refine(hasEmailOrPhone, emailOrPhone);

export type ContactValues = z.input<typeof newContactSchema>;

export type ContactDetails = z.output<typeof newContactSchema>;

export type ChangeContactValues = z.input<typeof changeContactSchema>;

export interface ChangeableContact {
  readonly id: string;
  readonly name: string;
  readonly jobTitle: string | undefined;
  readonly contactFor: readonly ContactPurpose[];
  readonly workEmail: string | undefined;
  readonly phoneNumber: string | undefined;
  readonly version: string;
}

export function newContactValues(clientId: string): ContactValues {
  return { clientId, name: "", jobTitle: "", contactFor: [], workEmail: "", phoneNumber: "" };
}

export function changeContactValues(clientId: string, contact: ChangeableContact): ChangeContactValues {
  return {
    clientId,
    id: contact.id,
    name: contact.name,
    jobTitle: contact.jobTitle ?? "",
    contactFor: [...contact.contactFor],
    workEmail: contact.workEmail ?? "",
    phoneNumber: contact.phoneNumber ?? "",
    version: contact.version,
  };
}

export const contactProblemFields: ProblemFields = { "contact.work-email-taken": "workEmail" };

export const newContactProblemMessages: ProblemMessages = {
  "concurrency.conflict": "Another contact of this client is being saved right now. Try again in a moment.",
  "client.not-found": "This client no longer exists.",
};

export const changeContactProblemMessages: ProblemMessages = {
  "concurrency.conflict":
    "Someone else changed this contact after the page was loaded, or another contact of this client is being saved right now. Try once more; if this message comes back, reload the page and make your changes again.",
  "contact.not-found":
    "This contact no longer exists. Reload the page to see the contact people as they are now.",
  "client.not-found": "This client no longer exists.",
};

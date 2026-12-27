import type { ClientResponse, CreateClientRequest } from "@dewiride/erp-api-client";
import { z } from "zod";

import { formMessages } from "@/shared/forms/errors/form-messages";
import type { ProblemMessages } from "@/shared/forms/errors/problem-to-form-state";
import { optionalEmail, optionalPhoneNumber } from "@/shared/forms/schemas/contact-details";
import { optionalInput, requiredText } from "@/shared/forms/schemas/field-schemas";
import { gstinSchema, tanSchema } from "@/shared/forms/schemas/indian-identifiers";

import { clientKinds } from "../../clients/lists/clients.list.ts";

export const textMaxLength = 100;

export const postalCodeMaxLength = 16;

export const maxPaymentDays = 365;

export const versionMaxLength = 64;

const india = "IN";

export const usualPaymentDays = "30";

const pinCodeMissing = "Enter the PIN code.";

const paymentDaysMissing = "Enter the days until payment is due.";

const paymentDaysMalformed = `Enter a whole number of days from 0 to ${maxPaymentDays}.`;

export const clientIdSchema = z.uuid({ error: formMessages.pageOutOfDate });

export const clientVersionSchema = z
  .string({ error: formMessages.pageOutOfDate })
  .min(1, { error: formMessages.pageOutOfDate })
  .max(versionMaxLength, { error: formMessages.pageOutOfDate });

const names = {
  legalName: requiredText(textMaxLength, { required: "Enter the legal name." }),
  tradeName: optionalText(),
};

const street = {
  addressLine1: requiredText(textMaxLength, { required: "Enter the first line of the address." }),
  addressLine2: optionalText(),
  city: requiredText(textMaxLength, { required: "Enter the city." }),
};

const stateCode = z.string().regex(/^[0-9]{2}$/, { error: "Choose the State or Union Territory." });

const pinCode = z
  .string()
  .overwrite((value) => value.replace(/\s/g, ""))
  .min(1, { error: pinCodeMissing, abort: true })
  .regex(/^[1-9][0-9]{5}$/, { error: "Enter a 6-digit PIN code that does not start with 0." });

// The space inside a postal code pasted from a letter can be one that never breaks a line, which looks like any other.
const postalCodeAbroad = optionalInput(
  z
    .string()
    .overwrite((value) => value.trim().replace(/\s+/g, " "))
    .max(postalCodeMaxLength, { error: `Use ${postalCodeMaxLength} characters or fewer.`, abort: true })
    .regex(/^[A-Za-z0-9 -]+$/, { error: "Use letters, digits, spaces and hyphens." }),
);

const countryAbroad = z
  .string()
  .regex(/^[A-Z]{2}$/, { error: "Choose the country.", abort: true })
  .refine((code) => code !== india, { error: "Choose a country outside India." });

const contact = { invoiceEmail: optionalEmail(), phoneNumber: optionalPhoneNumber({ landlines: true }) };

const currency = z.string().regex(/^[A-Z]{3}$/, { error: "Choose the currency." });

const paymentDays = z
  .string()
  .trim()
  .min(1, { error: paymentDaysMissing, abort: true })
  .regex(/^[0-9]{1,3}$/, { error: paymentDaysMalformed, abort: true })
  .transform(Number)
  .refine((days) => days <= maxPaymentDays, { error: paymentDaysMalformed });

const tan = optionalInput(tanSchema);

// A box the chosen kind does not have keeps what was typed in it before the kind changed, which is neither checked nor sent.
const notAsked = z.string().transform((): undefined => undefined);

const withGstin = z.object({
  kind: z.literal(["registered", "specialEconomicZone"]),
  gstin: gstinSchema,
  ...names,
  ...street,
  stateCode: notAsked,
  postalCode: pinCode,
  countryCode: notAsked,
  ...contact,
  currency: notAsked,
  paymentDays,
  tan,
});

const withoutGstin = z.object({
  kind: z.literal("unregistered"),
  gstin: notAsked,
  ...names,
  ...street,
  stateCode,
  postalCode: pinCode,
  countryCode: notAsked,
  ...contact,
  currency: notAsked,
  paymentDays,
  tan,
});

const abroad = z.object({
  kind: z.literal("overseas"),
  gstin: notAsked,
  ...names,
  ...street,
  stateCode: notAsked,
  postalCode: postalCodeAbroad,
  countryCode: countryAbroad,
  ...contact,
  currency,
  paymentDays,
  tan: notAsked,
});

const typed = z.string({ error: formMessages.pageOutOfDate });

const boxes = z.object({
  kind: z.enum(clientKinds, { error: "Choose the kind of client." }),
  gstin: typed,
  legalName: typed,
  tradeName: typed,
  addressLine1: typed,
  addressLine2: typed,
  city: typed,
  stateCode: typed,
  postalCode: typed,
  countryCode: typed,
  invoiceEmail: typed,
  phoneNumber: typed,
  currency: typed,
  paymentDays: typed,
  tan: typed,
});

const record = { id: clientIdSchema, version: clientVersionSchema };

export const everyKindSchema = z.object({ ...names, ...street, ...contact, paymentDays });

// The form holds every box as text whatever the kind, and the kind then decides which of them are checked and how. A schema
// that takes more of a client than its boxes adds the rest to each of these.
export const clientSchemas = { boxes, withGstin, withoutGstin, abroad } as const;

export const newClientSchema = boxes.pipe(z.discriminatedUnion("kind", [withGstin, withoutGstin, abroad]));

export const changeClientSchema = boxes
  .extend(record)
  .pipe(
    z.discriminatedUnion("kind", [
      withGstin.extend(record),
      withoutGstin.extend(record),
      abroad.extend(record),
    ]),
  );

export type ClientValues = z.input<typeof newClientSchema>;

export type ClientDetails = z.output<typeof newClientSchema>;

export type ChangeClientValues = z.input<typeof changeClientSchema>;

export const newClientValues: ClientValues = {
  kind: "registered",
  gstin: "",
  legalName: "",
  tradeName: "",
  addressLine1: "",
  addressLine2: "",
  city: "",
  stateCode: "",
  postalCode: "",
  countryCode: "",
  invoiceEmail: "",
  phoneNumber: "",
  currency: "",
  paymentDays: usualPaymentDays,
  tan: "",
};

export function clientRequest(details: ClientDetails): CreateClientRequest {
  return {
    kind: details.kind,
    gstin: details.gstin ?? null,
    legalName: details.legalName,
    tradeName: details.tradeName ?? null,
    addressLine1: details.addressLine1,
    addressLine2: details.addressLine2 ?? null,
    city: details.city,
    stateCode: details.stateCode ?? null,
    postalCode: details.postalCode ?? null,
    countryCode: details.countryCode ?? null,
    invoiceEmail: details.invoiceEmail ?? null,
    phoneNumber: details.phoneNumber ?? null,
    currency: details.currency ?? null,
    paymentDays: details.paymentDays,
    tan: details.tan ?? null,
  };
}

// India and the rupee are what a client in India has without being asked, so its country and currency boxes start empty for
// someone who changes its kind to a client outside India.
export function changeClientValues(client: ClientResponse & { readonly id: string }): ChangeClientValues {
  const outside = client.kind === "overseas";
  return {
    id: client.id,
    kind: client.kind ?? newClientValues.kind,
    gstin: client.gstin ?? "",
    legalName: client.legalName ?? "",
    tradeName: client.tradeName ?? "",
    addressLine1: client.addressLine1 ?? "",
    addressLine2: client.addressLine2 ?? "",
    city: client.city ?? "",
    stateCode: client.stateCode ?? "",
    postalCode: client.postalCode ?? "",
    countryCode: outside ? (client.countryCode ?? "") : "",
    invoiceEmail: client.invoiceEmail ?? "",
    phoneNumber: client.phoneNumber ?? "",
    currency: outside ? (client.currency ?? "") : "",
    paymentDays:
      client.paymentDays === null || client.paymentDays === undefined ? "" : `${client.paymentDays}`,
    tan: client.tan ?? "",
    version: client.version ?? "",
  };
}

// The first two digits of a GSTIN are the GST code of the State the business is registered in.
export function stateCodeOf(gstin: string): string | null {
  return /^[0-9]{2}/.exec(gstin.trim())?.[0] ?? null;
}

export const newClientProblemMessages: ProblemMessages = {
  "concurrency.conflict": "Another client is being saved right now. Try again in a moment.",
};

export const changeClientProblemMessages: ProblemMessages = {
  "concurrency.conflict":
    "Someone else changed this client after the page was loaded, or another client is being saved right now. Try once more; if this message comes back, reload the page and make your changes again.",
  "client.not-found": "This client no longer exists.",
};

export function optionalText() {
  return optionalInput(
    z
      .string()
      .trim()
      .max(textMaxLength, { error: `Use ${textMaxLength} characters or fewer.` }),
  );
}

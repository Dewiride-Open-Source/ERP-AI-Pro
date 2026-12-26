"use server";

import type { ClientResponse, CreateClientRequest } from "@dewiride/erp-api-client";
import { refresh } from "next/cache";
import { unstable_rethrow } from "next/navigation";

import { callApi } from "@/shared/api/client";
import { holdsPermission } from "@/shared/auth/permissions";
import { requireSignedInPerson } from "@/shared/auth/session";
import { formMessages } from "@/shared/forms/errors/form-messages";
import { problemToFormState } from "@/shared/forms/errors/problem-to-form-state";
import { parseSubmission } from "@/shared/forms/schemas/parse-submission";
import {
  formFailed,
  formSucceeded,
  type FailedFormState,
  type FormState,
  type InvalidFormState,
  type SucceededFormState,
} from "@/shared/forms/state/form-state";

import {
  changeClientProblemMessages,
  changeClientSchema,
  newClientProblemMessages,
  newClientSchema,
  type ClientDetails,
} from "../forms/client.schema";

export type NewClientAnswer =
  | InvalidFormState
  | FailedFormState
  | (SucceededFormState & { readonly clientId: string; readonly clientName: string });

export async function createClient(_previous: FormState, submission: unknown): Promise<NewClientAnswer> {
  const person = await requireSignedInPerson();
  if (!holdsPermission(person, "clients.core.clients.create")) return formFailed(formMessages.forbidden);
  const parsed = await parseSubmission(newClientSchema, submission, { idempotent: true });
  if (!parsed.ok) return parsed.state;

  let created: ClientResponse;
  try {
    created = await callApi((client) =>
      client.api.clients.core.clients.post(details(parsed.data), {
        headers: { "Idempotency-Key": parsed.idempotencyKey },
      }),
    );
  } catch (error) {
    unstable_rethrow(error);
    return problemToFormState(error, { messages: newClientProblemMessages });
  }
  if (!created.id || !created.legalName) return formFailed(formMessages.serverFailed);
  refresh();
  return { status: "succeeded", clientId: created.id, clientName: created.legalName };
}

export async function changeClient(_previous: FormState, submission: unknown): Promise<FormState> {
  const person = await requireSignedInPerson();
  if (!holdsPermission(person, "clients.core.clients.change")) return formFailed(formMessages.forbidden);
  const parsed = await parseSubmission(changeClientSchema, submission);
  if (!parsed.ok) return parsed.state;

  const { id, version } = parsed.data;
  try {
    await callApi((client) =>
      client.api.clients.core.clients.byId(id).put({ ...details(parsed.data), version }),
    );
  } catch (error) {
    unstable_rethrow(error);
    return problemToFormState(error, { messages: changeClientProblemMessages });
  }
  refresh();
  return formSucceeded();
}

function details(values: ClientDetails): CreateClientRequest {
  return {
    kind: values.kind,
    gstin: values.gstin ?? null,
    legalName: values.legalName,
    tradeName: values.tradeName ?? null,
    addressLine1: values.addressLine1,
    addressLine2: values.addressLine2 ?? null,
    city: values.city,
    stateCode: values.stateCode ?? null,
    postalCode: values.postalCode ?? null,
    countryCode: values.countryCode ?? null,
    invoiceEmail: values.invoiceEmail ?? null,
    phoneNumber: values.phoneNumber ?? null,
    currency: values.currency ?? null,
    paymentDays: values.paymentDays,
    tan: values.tan ?? null,
  };
}

"use server";

import type { CreateEngagementRequest, EngagementResponse } from "@dewiride/erp-api-client";
import { refresh } from "next/cache";
import { unstable_rethrow } from "next/navigation";

import { callApi } from "@/shared/api/client";
import { apiDateOf, type ApiDate } from "@/shared/api/dates/date-only";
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
  changeEngagementProblemMessages,
  changeEngagementSchema,
  newEngagementProblemMessages,
  newEngagementSchema,
  type EngagementDetails,
} from "../forms/engagement.schema";

const newContract = newEngagementSchema();

const changedContract = changeEngagementSchema();

export type NewEngagementAnswer =
  | InvalidFormState
  | FailedFormState
  | (SucceededFormState & { readonly engagementId: string; readonly engagementName: string });

export async function createEngagement(
  _previous: FormState,
  submission: unknown,
): Promise<NewEngagementAnswer> {
  const person = await requireSignedInPerson();
  if (!holdsPermission(person, "clients.core.clients.change")) return formFailed(formMessages.forbidden);
  const parsed = await parseSubmission(newContract, submission, { idempotent: true });
  if (!parsed.ok) return parsed.state;

  let created: EngagementResponse;
  try {
    created = await callApi((client) =>
      client.api.clients.core.clients.byId(parsed.data.clientId).engagements.post(details(parsed.data), {
        headers: { "Idempotency-Key": parsed.idempotencyKey },
      }),
    );
  } catch (error) {
    unstable_rethrow(error);
    return problemToFormState(error, { messages: newEngagementProblemMessages });
  }
  if (!created.id || !created.name) return formFailed(formMessages.serverFailed);
  refresh();
  return { status: "succeeded", engagementId: created.id, engagementName: created.name };
}

export async function changeEngagement(_previous: FormState, submission: unknown): Promise<FormState> {
  const person = await requireSignedInPerson();
  if (!holdsPermission(person, "clients.core.clients.change")) return formFailed(formMessages.forbidden);
  const parsed = await parseSubmission(changedContract, submission);
  if (!parsed.ok) return parsed.state;

  const { clientId, id, version } = parsed.data;
  try {
    await callApi((client) =>
      client.api.clients.core.clients
        .byId(clientId)
        .engagements.byEngagementId(id)
        .put({ ...details(parsed.data), version }),
    );
  } catch (error) {
    unstable_rethrow(error);
    return problemToFormState(error, { messages: changeEngagementProblemMessages });
  }
  refresh();
  return formSucceeded();
}

// A rate without a date applies from the first day of the contract.
function details(values: EngagementDetails): CreateEngagementRequest {
  return {
    name: values.name,
    startsOn: apiDateOf(values.startsOn),
    endsOn: optionalDate(values.endsOn),
    billing: values.billing,
    amount: values.amount === undefined ? null : Number(values.amount),
    rates:
      values.rates?.map(({ designationId, unit, amount, effectiveFrom }) => ({
        designationId,
        unit,
        amount: Number(amount),
        effectiveFrom: apiDateOf(effectiveFrom ?? values.startsOn),
      })) ?? null,
    milestones:
      values.milestones?.map(({ milestoneId, name, amount, expectedOn }) => ({
        id: milestoneId ?? null,
        name,
        amount: Number(amount),
        expectedOn: apiDateOf(expectedOn),
      })) ?? null,
    orderNumber: values.orderNumber ?? null,
    orderDate: optionalDate(values.orderDate),
    responsibleId: values.responsibleId,
    reminderDays: values.reminderDays ?? null,
  };
}

function optionalDate(date: string | undefined): ApiDate | null {
  return date === undefined ? null : apiDateOf(date);
}

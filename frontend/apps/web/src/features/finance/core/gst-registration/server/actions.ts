"use server";

import { refresh } from "next/cache";
import { unstable_rethrow } from "next/navigation";

import { callApi } from "@/shared/api/client";
import { holdsPermission } from "@/shared/auth/permissions";
import { requireSignedInPerson } from "@/shared/auth/session";
import { formMessages } from "@/shared/forms/errors/form-messages";
import { problemToFormState } from "@/shared/forms/errors/problem-to-form-state";
import { parseSubmission } from "@/shared/forms/schemas/parse-submission";
import { formFailed, formSucceeded, type FormState } from "@/shared/forms/state/form-state";

import {
  changeGstNumberProblemMessages,
  changeGstNumberSchema,
  newGstNumberProblemMessages,
  newGstNumberSchema,
} from "../forms/gst-number.schema";

export async function enterGstNumber(_previous: FormState, submission: unknown): Promise<FormState> {
  const person = await requireSignedInPerson();
  if (!holdsPermission(person, "finance.core.gst-registration.change"))
    return formFailed(formMessages.forbidden);
  const parsed = await parseSubmission(newGstNumberSchema, submission, { idempotent: true });
  if (!parsed.ok) return parsed.state;

  const { gstin } = parsed.data;
  try {
    await callApi((client) =>
      client.api.finance.core.gstRegistration.post(
        { gstin },
        { headers: { "Idempotency-Key": parsed.idempotencyKey } },
      ),
    );
  } catch (error) {
    unstable_rethrow(error);
    return problemToFormState(error, { messages: newGstNumberProblemMessages });
  }
  refresh();
  return formSucceeded();
}

export async function changeGstNumber(_previous: FormState, submission: unknown): Promise<FormState> {
  const person = await requireSignedInPerson();
  if (!holdsPermission(person, "finance.core.gst-registration.change"))
    return formFailed(formMessages.forbidden);
  const parsed = await parseSubmission(changeGstNumberSchema, submission);
  if (!parsed.ok) return parsed.state;

  const { gstin, version } = parsed.data;
  try {
    await callApi((client) => client.api.finance.core.gstRegistration.put({ gstin, version }));
  } catch (error) {
    unstable_rethrow(error);
    return problemToFormState(error, { messages: changeGstNumberProblemMessages });
  }
  refresh();
  return formSucceeded();
}

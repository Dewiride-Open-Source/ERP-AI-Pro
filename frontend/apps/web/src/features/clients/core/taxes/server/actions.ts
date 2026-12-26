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

import { taxDeductionProblemMessages, taxDeductionSchema } from "../forms/tax-deduction.schema";

export async function chooseTaxDeduction(_previous: FormState, submission: unknown): Promise<FormState> {
  const person = await requireSignedInPerson();
  if (!holdsPermission(person, "clients.core.clients.change")) return formFailed(formMessages.forbidden);
  const parsed = await parseSubmission(taxDeductionSchema, submission);
  if (!parsed.ok) return parsed.state;

  const { id, taxDeduction, version } = parsed.data;
  try {
    await callApi((client) =>
      client.api.clients.core.clients.byId(id).taxDeduction.put({ taxDeduction, version }),
    );
  } catch (error) {
    unstable_rethrow(error);
    return problemToFormState(error, { messages: taxDeductionProblemMessages });
  }
  refresh();
  return formSucceeded();
}

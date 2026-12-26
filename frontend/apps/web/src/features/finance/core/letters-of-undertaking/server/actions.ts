"use server";

import { refresh } from "next/cache";
import { unstable_rethrow } from "next/navigation";

import { callApi, sendApi } from "@/shared/api/client";
import { ApiError } from "@/shared/api/problem-details";
import { holdsPermission } from "@/shared/auth/permissions";
import { requireSignedInPerson } from "@/shared/auth/session";
import { formMessages } from "@/shared/forms/errors/form-messages";
import { problemToFormState } from "@/shared/forms/errors/problem-to-form-state";
import { parseSubmission } from "@/shared/forms/schemas/parse-submission";
import { formFailed, formSucceeded, type FormState } from "@/shared/forms/state/form-state";

import {
  changeLetterProblemMessages,
  changeLetterSchema,
  financialYearSchema,
  letterDeletionProblemMessages,
  newLetterProblemMessages,
  newLetterSchema,
} from "../forms/letter.schema";

export type LetterDeletion =
  | { readonly done: true; readonly alreadyDeleted: boolean }
  | { readonly done: false; readonly message: string; readonly reference?: string | undefined };

export async function addLetter(_previous: FormState, submission: unknown): Promise<FormState> {
  const person = await requireSignedInPerson();
  if (!holdsPermission(person, "finance.core.gst-registration.change"))
    return formFailed(formMessages.forbidden);
  const parsed = await parseSubmission(newLetterSchema, submission, { idempotent: true });
  if (!parsed.ok) return parsed.state;

  const { financialYear, number } = parsed.data;
  try {
    await callApi((client) =>
      client.api.finance.core.gstRegistration.lettersOfUndertaking.post(
        { financialYear, number },
        { headers: { "Idempotency-Key": parsed.idempotencyKey } },
      ),
    );
  } catch (error) {
    unstable_rethrow(error);
    return problemToFormState(error, { messages: newLetterProblemMessages });
  }
  refresh();
  return formSucceeded();
}

export async function changeLetter(_previous: FormState, submission: unknown): Promise<FormState> {
  const person = await requireSignedInPerson();
  if (!holdsPermission(person, "finance.core.gst-registration.change"))
    return formFailed(formMessages.forbidden);
  const parsed = await parseSubmission(changeLetterSchema, submission);
  if (!parsed.ok) return parsed.state;

  const { financialYear, number, version } = parsed.data;
  try {
    await callApi((client) =>
      client.api.finance.core.gstRegistration.lettersOfUndertaking
        .byFinancialYear(financialYear)
        .put({ number, version }),
    );
  } catch (error) {
    unstable_rethrow(error);
    return problemToFormState(error, { messages: changeLetterProblemMessages });
  }
  refresh();
  return formSucceeded();
}

// An LUT someone else deleted first counts as deleted; the refreshed list then leaves it out either way.
export async function deleteLetter(financialYear: string): Promise<LetterDeletion> {
  const person = await requireSignedInPerson();
  if (!holdsPermission(person, "finance.core.gst-registration.change"))
    return { done: false, message: formMessages.forbidden };
  const year = financialYearSchema.safeParse(financialYear);
  if (!year.success) return { done: false, message: formMessages.pageOutOfDate };

  let alreadyDeleted = false;
  try {
    await sendApi((client) =>
      client.api.finance.core.gstRegistration.lettersOfUndertaking.byFinancialYear(year.data).delete(),
    );
  } catch (error) {
    unstable_rethrow(error);
    if (!(error instanceof ApiError && error.problem.code === "letter-of-undertaking.not-found")) {
      const state = problemToFormState(error, { messages: letterDeletionProblemMessages });
      return state.status === "failed"
        ? { done: false, message: state.message, reference: state.reference }
        : { done: false, message: formMessages.pageOutOfDate };
    }
    alreadyDeleted = true;
  }
  refresh();
  return { done: true, alreadyDeleted };
}

"use server";

import type { CreateContactRequest } from "@dewiride/erp-api-client";
import { refresh } from "next/cache";
import { unstable_rethrow } from "next/navigation";
import { z } from "zod";

import { callApi, sendApi } from "@/shared/api/client";
import { ApiError } from "@/shared/api/problem-details";
import { holdsPermission } from "@/shared/auth/permissions";
import { requireSignedInPerson } from "@/shared/auth/session";
import { formMessages } from "@/shared/forms/errors/form-messages";
import { problemToFormState } from "@/shared/forms/errors/problem-to-form-state";
import { parseSubmission } from "@/shared/forms/schemas/parse-submission";
import { formFailed, formSucceeded, type FormState } from "@/shared/forms/state/form-state";

import {
  pageOutOfDate,
  refusedOutcome,
  type ClientDeletionOutcome,
} from "../../details/components/client-action-text";
import { clientIdSchema } from "../../entry/forms/client.schema";
import { contactDeletionProblemMessages } from "../components/contact-text";
import {
  changeContactProblemMessages,
  changeContactSchema,
  contactIdSchema,
  contactProblemFields,
  newContactProblemMessages,
  newContactSchema,
  type ContactDetails,
} from "../forms/contact.schema";

const deletionRequest = z.object({ clientId: clientIdSchema, contactId: contactIdSchema });

const contactNotFound = "contact.not-found";

export async function addContact(_previous: FormState, submission: unknown): Promise<FormState> {
  const person = await requireSignedInPerson();
  if (!holdsPermission(person, "clients.core.clients.change")) return formFailed(formMessages.forbidden);
  const parsed = await parseSubmission(newContactSchema, submission, { idempotent: true });
  if (!parsed.ok) return parsed.state;

  const { clientId } = parsed.data;
  try {
    await callApi((client) =>
      client.api.clients.core.clients.byId(clientId).contacts.post(details(parsed.data), {
        headers: { "Idempotency-Key": parsed.idempotencyKey },
      }),
    );
  } catch (error) {
    unstable_rethrow(error);
    return problemToFormState(error, { messages: newContactProblemMessages, fields: contactProblemFields });
  }
  refresh();
  return formSucceeded();
}

export async function changeContact(_previous: FormState, submission: unknown): Promise<FormState> {
  const person = await requireSignedInPerson();
  if (!holdsPermission(person, "clients.core.clients.change")) return formFailed(formMessages.forbidden);
  const parsed = await parseSubmission(changeContactSchema, submission);
  if (!parsed.ok) return parsed.state;

  const { clientId, id, version } = parsed.data;
  try {
    await callApi((client) =>
      client.api.clients.core.clients
        .byId(clientId)
        .contacts.byContactId(id)
        .put({ ...details(parsed.data), version }),
    );
  } catch (error) {
    unstable_rethrow(error);
    return problemToFormState(error, {
      messages: changeContactProblemMessages,
      fields: contactProblemFields,
    });
  }
  refresh();
  return formSucceeded();
}

// A contact someone else deleted first counts as deleted; the refreshed list then leaves it out either way.
export async function deleteContact(clientId: string, contactId: string): Promise<ClientDeletionOutcome> {
  const person = await requireSignedInPerson();
  if (!holdsPermission(person, "clients.core.clients.change"))
    return { done: false, message: formMessages.forbidden };
  const parsed = deletionRequest.safeParse({ clientId, contactId });
  if (!parsed.success) return { done: false, message: pageOutOfDate };

  let alreadyDeleted = false;
  try {
    await sendApi((client) =>
      client.api.clients.core.clients
        .byId(parsed.data.clientId)
        .contacts.byContactId(parsed.data.contactId)
        .delete(),
    );
  } catch (error) {
    unstable_rethrow(error);
    if (!(error instanceof ApiError && error.problem.code === contactNotFound)) {
      return refusedOutcome(problemToFormState(error, { messages: contactDeletionProblemMessages }));
    }
    alreadyDeleted = true;
  }
  refresh();
  return { done: true, alreadyDeleted };
}

function details(values: ContactDetails): CreateContactRequest {
  return {
    name: values.name,
    jobTitle: values.jobTitle ?? null,
    contactFor: values.contactFor,
    workEmail: values.workEmail ?? null,
    phoneNumber: values.phoneNumber ?? null,
  };
}

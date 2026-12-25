"use server";

import type { ChangeClientStatusRequest } from "@dewiride/erp-api-client";
import { refresh } from "next/cache";
import { unstable_rethrow } from "next/navigation";
import { z } from "zod";

import { callApi, sendApi } from "@/shared/api/client";
import { ApiError } from "@/shared/api/problem-details";
import { holdsPermission } from "@/shared/auth/permissions";
import { requireSignedInPerson } from "@/shared/auth/session";
import { formMessages } from "@/shared/forms/errors/form-messages";
import { problemToFormState } from "@/shared/forms/errors/problem-to-form-state";

import { clientStatuses } from "../../clients/lists/clients.list";
import { clientIdSchema, clientVersionSchema } from "../../entry/forms/client.schema";
import {
  deletionProblemMessages,
  pageOutOfDate,
  refusedOutcome,
  statusProblemMessages,
  type ClientDeletionOutcome,
  type ClientStatusOutcome,
} from "../components/client-action-text";

const statusChangeRequest = z.object({
  id: clientIdSchema,
  status: z.enum(clientStatuses),
  version: clientVersionSchema,
});

const clientNotFound = "client.not-found";

export async function changeClientStatus(
  id: string,
  status: string,
  version: string,
): Promise<ClientStatusOutcome> {
  const person = await requireSignedInPerson();
  if (!holdsPermission(person, "clients.core.clients.change"))
    return { done: false, message: formMessages.forbidden };
  const parsed = statusChangeRequest.safeParse({ id, status, version });
  if (!parsed.success) return { done: false, message: pageOutOfDate };

  try {
    await callApi((client) =>
      client.api.clients.core.clients.byId(parsed.data.id).status.put(statusRequest(parsed.data)),
    );
  } catch (error) {
    unstable_rethrow(error);
    return refusedOutcome(problemToFormState(error, { messages: statusProblemMessages }));
  }
  refresh();
  return { done: true };
}

// The page of a deleted client answers "not found", so the page that deleted it moves on itself instead of being refreshed;
// a client someone else deleted first counts as deleted.
export async function deleteClient(id: string): Promise<ClientDeletionOutcome> {
  const person = await requireSignedInPerson();
  if (!holdsPermission(person, "clients.core.clients.change"))
    return { done: false, message: formMessages.forbidden };
  const parsed = clientIdSchema.safeParse(id);
  if (!parsed.success) return { done: false, message: pageOutOfDate };

  try {
    await sendApi((client) => client.api.clients.core.clients.byId(parsed.data).delete());
  } catch (error) {
    unstable_rethrow(error);
    if (error instanceof ApiError && error.problem.code === clientNotFound) {
      return { done: true, alreadyDeleted: true };
    }
    return refusedOutcome(problemToFormState(error, { messages: deletionProblemMessages }));
  }
  return { done: true, alreadyDeleted: false };
}

function statusRequest({ status, version }: z.output<typeof statusChangeRequest>): ChangeClientStatusRequest {
  return { status, version };
}
